using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;

namespace SporSalonu.Business.YapayZeka
{
    // Google Gemini REST API (generateContent). Anahtar koda yazılmaz; appsettings.json'dan
    // (repoya yüklenmeyen dosya) veya SPORSALONU_Gemini__ApiKey ortam değişkeninden gelir.
    public class GeminiIstemcisi : IYapayZekaIstemcisi
    {
        private const string AdresKoku = "https://generativelanguage.googleapis.com/v1beta/";

        private readonly HttpClient http;
        private readonly string apiAnahtari;
        private readonly string model;
        private readonly TimeSpan zamanAsimi;
        private readonly TimeSpan tekrarBekleme;
        private const int EnFazlaDeneme = 3;

        public string Ad
        {
            get { return $"Google Gemini ({model})"; }
        }

        public GeminiIstemcisi(string? apiAnahtari, string? model = null, HttpClient? http = null, TimeSpan? zamanAsimi = null,
            TimeSpan? tekrarBekleme = null)
        {
            if (string.IsNullOrWhiteSpace(apiAnahtari) || apiAnahtari.Contains("BURAYA", StringComparison.OrdinalIgnoreCase))
                throw new YapayZekaHatasi("Gemini API anahtarı ayarlanmamış. appsettings.json dosyasındaki Gemini:ApiKey alanına anahtarınızı yazın.");

            this.apiAnahtari = apiAnahtari.Trim();
            this.model = string.IsNullOrWhiteSpace(model) ? "gemini-3.5-flash-lite" : model.Trim();
            this.http = http ?? new HttpClient();
            this.http.BaseAddress ??= new Uri(AdresKoku);
            this.zamanAsimi = zamanAsimi ?? TimeSpan.FromSeconds(60);
            this.tekrarBekleme = tekrarBekleme ?? TimeSpan.FromSeconds(2);
        }

        public async Task<string> MetinUretAsync(string sistemTalimati, string istem, CancellationToken iptal = default)
        {
            JsonObject govde = new JsonObject
            {
                ["systemInstruction"] = new JsonObject { ["parts"] = new JsonArray(new JsonObject { ["text"] = sistemTalimati }) },
                ["contents"] = new JsonArray(new JsonObject
                {
                    ["role"] = "user",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = istem })
                }),
                ["generationConfig"] = new JsonObject { ["maxOutputTokens"] = 4096 }
            };

            using CancellationTokenSource sure = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            sure.CancelAfter(zamanAsimi);

            string json;
            HttpStatusCode kod;
            try
            {
                (kod, json) = await GonderAsync(govde.ToJsonString(), sure.Token);

                // Sunucu yoğunken (5xx) kısa süre sonra genellikle cevap verir; kullanıcıya hata göstermeden tekrar denenir
                for (int deneme = 1; deneme < EnFazlaDeneme && (int)kod >= 500; deneme++)
                {
                    await Task.Delay(tekrarBekleme * deneme, sure.Token);
                    (kod, json) = await GonderAsync(govde.ToJsonString(), sure.Token);
                }
            }
            catch (OperationCanceledException) when (iptal.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException hata)
            {
                throw new YapayZekaHatasi($"Yapay zekâ {zamanAsimi.TotalSeconds:0} saniye içinde cevap vermedi. Tekrar deneyin.", hata);
            }
            catch (HttpRequestException hata)
            {
                throw new YapayZekaHatasi("Yapay zekâ servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", hata);
            }

            if (kod != HttpStatusCode.OK)
                throw new YapayZekaHatasi(HataMesaji(kod, json));

            return CevabiCozumle(json);
        }

        private async Task<(HttpStatusCode Kod, string Json)> GonderAsync(string govde, CancellationToken iptal)
        {
            using HttpRequestMessage istek = new HttpRequestMessage(HttpMethod.Post, $"models/{model}:generateContent");
            istek.Headers.Add("x-goog-api-key", apiAnahtari); // anahtar adreste değil başlıkta gider
            istek.Content = new StringContent(govde, Encoding.UTF8, "application/json");

            using HttpResponseMessage cevap = await http.SendAsync(istek, iptal);
            return (cevap.StatusCode, await cevap.Content.ReadAsStringAsync(iptal));
        }

        public static string CevabiCozumle(string json)
        {
            try
            {
                JsonNode? kok = JsonNode.Parse(json);

                string? engel = kok?["promptFeedback"]?["blockReason"]?.GetValue<string>();
                if (engel != null)
                    throw new YapayZekaHatasi($"Yapay zekâ bu isteği güvenlik nedeniyle yanıtlamadı ({engel}).");

                JsonNode? aday = kok?["candidates"]?[0];
                StringBuilder metin = new StringBuilder();
                foreach (JsonNode? parca in aday?["content"]?["parts"]?.AsArray() ?? new JsonArray())
                    metin.Append(parca?["text"]?.GetValue<string>());

                if (metin.Length == 0)
                {
                    string neden = aday?["finishReason"]?.GetValue<string>() ?? "bilinmiyor";
                    throw new YapayZekaHatasi($"Yapay zekâ boş bir cevap döndürdü (neden: {neden}). Tekrar deneyin.");
                }
                return metin.ToString().Trim();
            }
            catch (Exception hata) when (hata is JsonException or InvalidOperationException)
            {
                throw new YapayZekaHatasi("Yapay zekâ servisinden anlaşılamayan bir cevap geldi.", hata);
            }
        }

        private static string HataMesaji(HttpStatusCode kod, string json)
        {
            string servisMesaji = "";
            try
            {
                servisMesaji = JsonNode.Parse(json)?["error"]?["message"]?.GetValue<string>() ?? "";
            }
            catch (JsonException)
            {
            }

            if (kod == HttpStatusCode.TooManyRequests)
                return "Gemini kullanım sınırı doldu. Biraz bekleyip tekrar deneyin.";
            if (kod == HttpStatusCode.Forbidden || servisMesaji.Contains("API key", StringComparison.OrdinalIgnoreCase))
                return "Gemini API anahtarı geçersiz veya yetkisiz. appsettings.json dosyasındaki anahtarı kontrol edin.";
            if (kod == HttpStatusCode.NotFound)
                return "Ayarlardaki Gemini modeli bulunamadı. Gemini:Model değerini kontrol edin.";
            if ((int)kod >= 500)
                return "Gemini servisi şu an yanıt veremiyor. Daha sonra tekrar deneyin.";
            return $"Gemini isteği reddetti ({(int)kod}): {servisMesaji}";
        }
    }
}
