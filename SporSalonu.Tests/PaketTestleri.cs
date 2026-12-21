using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;
using SporSalonu.Data;

namespace SporSalonu.Tests
{
    [Collection("Veritabani")]
    public class PaketTestleri
    {
        private readonly TestVeritabani db;

        public PaketTestleri(TestVeritabani db)
        {
            this.db = db;
        }

        private static UyelikPaketi Paket(string ad)
        {
            return new UyelikPaketi { Ad = ad, SureGun = 14, Fiyat = 700m };
        }

        [Fact]
        public async Task FiyatDegisince_EskiUyelikEtkilenmez()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            var s = db.Servisler(baglam);
            UyelikPaketi paket = await s.Paket.EkleAsync(Paket("İki Haftalık"));
            Uye uye = await s.Uye.EkleAsync(db.OrnekUye());
            Uyelik eski = await s.Uyelik.SatAsync(uye.Id, paket.Id, TestVeritabani.Bugun);

            paket.Fiyat = 900m;
            await s.Paket.GuncelleAsync(paket);
            Uyelik yeni = await s.Uyelik.SatAsync(uye.Id, paket.Id, TestVeritabani.Bugun);

            Assert.Equal(700m, eski.Fiyat);
            Assert.Equal(900m, yeni.Fiyat);
        }

        [Fact]
        public async Task SatilmisPaketSilinmez_SatilmamisSilinir()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            var s = db.Servisler(baglam);
            UyelikPaketi satilan = await s.Paket.EkleAsync(Paket("Satılan"));
            UyelikPaketi bos = await s.Paket.EkleAsync(Paket("Satılmayan"));
            Uye uye = await s.Uye.EkleAsync(db.OrnekUye());
            await s.Uyelik.SatAsync(uye.Id, satilan.Id, TestVeritabani.Bugun);

            await Assert.ThrowsAsync<IsKuraliHatasi>(() => s.Paket.SilAsync(satilan.Id));
            await s.Paket.SilAsync(bos.Id);

            List<UyelikPaketi> kalan = await s.Paket.TumunuGetirAsync();
            Assert.Contains(kalan, p => p.Id == satilan.Id);
            Assert.DoesNotContain(kalan, p => p.Id == bos.Id);
        }

        [Fact]
        public async Task SatistanKaldirilanPaket_Satilamaz()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            var s = db.Servisler(baglam);
            UyelikPaketi paket = await s.Paket.EkleAsync(Paket("Kampanya"));
            Uye uye = await s.Uye.EkleAsync(db.OrnekUye());
            paket.Aktif = false;
            await s.Paket.GuncelleAsync(paket);

            await Assert.ThrowsAsync<IsKuraliHatasi>(() => s.Uyelik.SatAsync(uye.Id, paket.Id, TestVeritabani.Bugun));
            Assert.DoesNotContain(await s.Uyelik.AktifPaketlerAsync(), p => p.Id == paket.Id);
        }

        [Fact]
        public async Task HataliPaket_Kaydedilmez()
        {
            using SporSalonuDbContext baglam = db.YeniBaglam();
            var s = db.Servisler(baglam);

            await Assert.ThrowsAsync<DogrulamaHatasi>(() => s.Paket.EkleAsync(Paket(" ")));
            await Assert.ThrowsAsync<DogrulamaHatasi>(() => s.Paket.EkleAsync(new UyelikPaketi { Ad = "Ücretsiz", SureGun = 30, Fiyat = 0 }));
            await Assert.ThrowsAsync<DogrulamaHatasi>(() => s.Paket.EkleAsync(new UyelikPaketi { Ad = "Süresiz", SureGun = 0, Fiyat = 10 }));
            await Assert.ThrowsAsync<IsKuraliHatasi>(() => s.Paket.EkleAsync(Paket("Yıllık"))); // hazır paketlerden biri
        }
    }
}
