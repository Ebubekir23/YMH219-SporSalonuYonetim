using SporSalonu.Business.YapayZeka;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Data.Yapilandirma;

namespace SporSalonu.UI.Altyapi
{
    // Gemini istemcisini ancak metin istendiğinde kurar. Böylece API anahtarı girilmemiş olsa bile
    // kayıtlı programlar görüntülenebilir; anahtar uyarısı yalnızca "Oluştur" düğmesinde çıkar.
    public class AyarliGemini : IYapayZekaIstemcisi
    {
        public string Ad => "Google Gemini";

        public Task<string> MetinUretAsync(string sistemTalimati, string istem, CancellationToken iptal = default)
        {
            (string? anahtar, string? model) = AyarOkuyucu.GeminiAyarlari();
            return new GeminiIstemcisi(anahtar, model).MetinUretAsync(sistemTalimati, istem, iptal);
        }
    }
}
