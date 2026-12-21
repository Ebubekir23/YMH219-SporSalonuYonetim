using System.Net;
using System.Text;
using SporSalonu.Business.Servisler;
using SporSalonu.Business.YapayZeka;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;
using SporSalonu.Data;
using SporSalonu.Data.Depolar;

namespace SporSalonu.Tests
{
    // Gerçek Gemini'ye istek atmadan: gelen istemi kaydedip hazır metin döndürür
    public class SahteYapayZeka : IYapayZekaIstemcisi
    {
        public string? SonIstem { get; private set; }
        public string Cevap { get; set; } = "1. Gün - Tüm Vücut\n- Squat: 3 x 12, 60 sn";

        public string Ad => "Sahte";

        public Task<string> MetinUretAsync(string sistemTalimati, string istem, CancellationToken iptal = default)
        {
            SonIstem = istem;
            return Task.FromResult(Cevap);
        }
    }

    public class SahteHttp : HttpMessageHandler
    {
        private readonly HttpStatusCode kod;
        private readonly string govde;

        public HttpRequestMessage? Istek { get; private set; }
        public string? IstekGovdesi { get; private set; }

        public SahteHttp(string govde, HttpStatusCode kod = HttpStatusCode.OK)
        {
            this.govde = govde;
            this.kod = kod;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istek = istek;
            IstekGovdesi = istek.Content == null ? null : await istek.Content.ReadAsStringAsync(iptal);
            return new HttpResponseMessage(kod) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };
        }
    }

    public class GeminiIstemcisiTestleri
    {
        private const string BasariliCevap = """
            {"candidates":[{"content":{"role":"model","parts":[{"text":"1. Gün - Bacak\n"},{"text":"- Squat: 3 x 10"}]},"finishReason":"STOP"}]}
            """;

        [Fact]
        public async Task Istek_AnahtarBasliktaGider_ParcalarBirlestirilir()
        {
            SahteHttp http = new SahteHttp(BasariliCevap);
            GeminiIstemcisi istemci = new GeminiIstemcisi("test-anahtari", "gemini-3.5-flash-lite", new HttpClient(http));

            string metin = await istemci.MetinUretAsync("sen antrenörsün", "program yaz");

            Assert.Equal("1. Gün - Bacak\n- Squat: 3 x 10", metin);
            Assert.Equal(HttpMethod.Post, http.Istek!.Method);
            Assert.EndsWith("/v1beta/models/gemini-3.5-flash-lite:generateContent", http.Istek.RequestUri!.AbsoluteUri);
            Assert.DoesNotContain("test-anahtari", http.Istek.RequestUri.AbsoluteUri); // anahtar adreste görünmez
            Assert.Equal("test-anahtari", http.Istek.Headers.GetValues("x-goog-api-key").Single());
            Assert.Contains("\"systemInstruction\"", http.IstekGovdesi);
            Assert.Contains("program yaz", http.IstekGovdesi);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("BURAYA_GEMINI_ANAHTARI")]
        public void AnahtarYoksa_AnlasilirHata(string? anahtar)
        {
            YapayZekaHatasi hata = Assert.Throws<YapayZekaHatasi>(() => new GeminiIstemcisi(anahtar));
            Assert.Contains("appsettings.json", hata.Message);
        }

        [Theory]
        [InlineData(HttpStatusCode.TooManyRequests, """{"error":{"code":429,"message":"Resource exhausted","status":"RESOURCE_EXHAUSTED"}}""", "kullanım sınırı")]
        [InlineData(HttpStatusCode.BadRequest, """{"error":{"code":400,"message":"API key not valid. Please pass a valid API key.","status":"INVALID_ARGUMENT"}}""", "anahtarı geçersiz")]
        [InlineData(HttpStatusCode.NotFound, """{"error":{"code":404,"message":"models/xyz is not found"}}""", "model")]
        [InlineData(HttpStatusCode.ServiceUnavailable, "", "yanıt veremiyor")]
        public async Task HataKodlari_TurkceMesajaCevrilir(HttpStatusCode kod, string govde, string beklenen)
        {
            GeminiIstemcisi istemci = new GeminiIstemcisi("anahtar", http: new HttpClient(new SahteHttp(govde, kod)), tekrarBekleme: TimeSpan.Zero);

            YapayZekaHatasi hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.MetinUretAsync("a", "b"));

            Assert.Contains(beklenen, hata.Message);
        }

        [Theory]
        [InlineData("""{"promptFeedback":{"blockReason":"SAFETY"}}""", "güvenlik")]
        [InlineData("""{"candidates":[{"finishReason":"MAX_TOKENS","content":{"parts":[]}}]}""", "MAX_TOKENS")]
        [InlineData("bozuk", "anlaşılamayan")]
        public void KullanilamayanCevap_Hata(string json, string beklenen)
        {
            YapayZekaHatasi hata = Assert.Throws<YapayZekaHatasi>(() => GeminiIstemcisi.CevabiCozumle(json));
            Assert.Contains(beklenen, hata.Message);
        }

        // İlk cevaplar 503, sonuncusu başarılı
        private class YogunSunucu : HttpMessageHandler
        {
            public int IstekSayisi { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
            {
                IstekSayisi++;
                bool basarili = IstekSayisi == 3;
                return Task.FromResult(new HttpResponseMessage(basarili ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent(basarili ? BasariliCevap : "{}")
                });
            }
        }

        [Fact]
        public async Task SunucuYogunsa_TekrarDener()
        {
            YogunSunucu sunucu = new YogunSunucu();
            GeminiIstemcisi istemci = new GeminiIstemcisi("anahtar", http: new HttpClient(sunucu), tekrarBekleme: TimeSpan.Zero);

            string metin = await istemci.MetinUretAsync("rol", "istem");

            Assert.NotEmpty(metin);
            Assert.Equal(3, sunucu.IstekSayisi);
        }
    }

    [Collection("Veritabani")]
    public class AntrenmanProgramiTestleri
    {
        private readonly TestVeritabani db;

        public AntrenmanProgramiTestleri(TestVeritabani db)
        {
            this.db = db;
        }

        private AntrenmanProgramiServisi Servis(SporSalonuDbContext baglam, IYapayZekaIstemcisi yz)
        {
            UyeRepository uyeler = new UyeRepository(baglam);
            OlcumServisi olcum = new OlcumServisi(new Repository<Olcum>(baglam), uyeler, () => TestVeritabani.Simdi);
            return new AntrenmanProgramiServisi(uyeler, new Repository<AntrenmanProgrami>(baglam), olcum, yz, () => TestVeritabani.Simdi);
        }

        [Fact]
        public async Task Istem_OlcumleriIcerir_KimlikBilgisiIcermez()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            ServisSeti s = db.Servisler(baglam);
            Uye uye = db.OrnekUye("Gizem", "Saklıoğlu");
            uye.BoyCm = 170;
            uye.Eposta = "gizem@ornek.com";
            await s.Uye.EkleAsync(uye);
            await s.Olcum.EkleAsync(new Olcum { UyeId = uye.Id, Tarih = TestVeritabani.Bugun.AddDays(-30), KiloKg = 80m });
            await s.Olcum.EkleAsync(new Olcum { UyeId = uye.Id, Tarih = TestVeritabani.Bugun, KiloKg = 78.5m, YagOrani = 24m });

            SahteYapayZeka yz = new SahteYapayZeka();
            await Servis(baglam, yz).OnerAsync(new ProgramIstegi
            {
                UyeId = uye.Id, Hedef = AntrenmanHedefi.KiloVerme, HaftalikGun = 4, Seviye = DeneyimSeviyesi.Baslangic, EkNot = "Sol dizinde hafif ağrı var"
            });

            string istem = yz.SonIstem!;
            Assert.Contains("Yaş: 26", istem);
            Assert.Contains("Güncel kilo: 78,5 kg", istem);
            Assert.Contains("Vücut kitle indeksi: 27,2 (Fazla kilolu)", istem);
            Assert.Contains("kilo değişimi: -1,5 kg", istem);
            Assert.Contains("Hedef: Kilo verme", istem);
            Assert.Contains("Haftada 4 gün", istem);
            Assert.Contains("dizinde", istem);

            Assert.DoesNotContain("Gizem", istem);
            Assert.DoesNotContain("Saklıoğlu", istem);
            Assert.DoesNotContain(uye.Telefon, istem);
            Assert.DoesNotContain("ornek.com", istem);
        }

        [Fact]
        public async Task Oneri_MarkdownTemizlenir_KaydedilinceListelenir()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            ServisSeti s = db.Servisler(baglam);
            Uye uye = await s.Uye.EkleAsync(db.OrnekUye());
            SahteYapayZeka yz = new SahteYapayZeka { Cevap = "## **1. Gün** - Göğüs\n* Bench press: 3 x 10\n" };
            AntrenmanProgramiServisi servis = Servis(baglam, yz);

            string metin = await servis.OnerAsync(new ProgramIstegi { UyeId = uye.Id, Hedef = AntrenmanHedefi.KasKazanma });
            Assert.Equal("1. Gün - Göğüs\n- Bench press: 3 x 10".Replace("\n", Environment.NewLine), metin);

            await servis.KaydetAsync(uye.Id, AntrenmanHedefi.KasKazanma, metin, yapayZekaIle: true);
            await servis.KaydetAsync(uye.Id, AntrenmanHedefi.GenelSaglik, "Elle yazılan program", yapayZekaIle: false);

            List<AntrenmanProgrami> liste = await servis.UyeninProgramlariAsync(uye.Id);
            Assert.Equal(2, liste.Count);
            Assert.Single(liste, p => p.YapayZekaIleOlusturuldu);
        }

        [Fact]
        public async Task GecersizIstek_YapayZekayaGitmeden_Reddedilir()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            ServisSeti s = db.Servisler(baglam);
            Uye uye = await s.Uye.EkleAsync(db.OrnekUye());
            SahteYapayZeka yz = new SahteYapayZeka();
            AntrenmanProgramiServisi servis = Servis(baglam, yz);

            await Assert.ThrowsAsync<DogrulamaHatasi>(() => servis.OnerAsync(new ProgramIstegi { UyeId = uye.Id, HaftalikGun = 0 }));
            await Assert.ThrowsAsync<DogrulamaHatasi>(() => servis.OnerAsync(new ProgramIstegi { UyeId = uye.Id, SeansDakika = 300 }));
            await Assert.ThrowsAsync<KayitBulunamadiHatasi>(() => servis.OnerAsync(new ProgramIstegi { UyeId = 999999 }));
            await Assert.ThrowsAsync<DogrulamaHatasi>(() => servis.KaydetAsync(uye.Id, AntrenmanHedefi.GenelSaglik, "   ", false));
            Assert.Null(yz.SonIstem);
        }
    }
}
