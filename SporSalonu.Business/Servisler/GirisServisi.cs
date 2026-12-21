using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.Business.Servisler
{
    // Turnike: yalnızca geçerli üyeliği olan aktif üyeler içeri girebilir
    public class GirisServisi
    {
        private readonly IUyeRepository uyeler;
        private readonly IRepository<GirisKaydi> girisler;
        private readonly Func<DateTime> simdi;

        public GirisServisi(IUyeRepository uyeler, IRepository<GirisKaydi> girisler, Func<DateTime>? simdi = null)
        {
            this.uyeler = uyeler;
            this.girisler = girisler;
            this.simdi = simdi ?? (() => DateTime.Now);
        }

        public async Task<GirisKaydi> GirisYapAsync(int uyeId)
        {
            Uye uye = await uyeler.DetayliGetirAsync(uyeId) ?? throw new KayitBulunamadiHatasi("Üye", uyeId);
            DateOnly bugun = DateOnly.FromDateTime(simdi());

            if (!uye.Aktif)
                throw new IsKuraliHatasi($"{uye.AdSoyad} pasif durumda, giriş yapamaz.");
            if (uye.AktifUyelik(bugun) == null)
                throw new IsKuraliHatasi($"{uye.AdSoyad} için geçerli bir üyelik yok veya süresi dolmuş.");
            if (await IcerideMiAsync(uyeId))
                throw new IsKuraliHatasi($"{uye.AdSoyad} zaten içeride (çıkış yapılmamış).");

            GirisKaydi kayit = new GirisKaydi { UyeId = uyeId, GirisZamani = simdi() };
            await girisler.EkleAsync(kayit);
            return kayit;
        }

        public async Task CikisYapAsync(int uyeId)
        {
            List<GirisKaydi> acik = await girisler.BulAsync(g => g.UyeId == uyeId && g.CikisZamani == null);
            if (acik.Count == 0)
                throw new IsKuraliHatasi("Bu üye için açık bir giriş kaydı yok.");

            foreach (GirisKaydi kayit in acik)
            {
                kayit.CikisZamani = simdi();
                await girisler.GuncelleAsync(kayit);
            }
        }

        public Task<bool> IcerideMiAsync(int uyeId)
        {
            return girisler.VarMiAsync(g => g.UyeId == uyeId && g.CikisZamani == null);
        }

        // O günün girişleri (en son giren başta)
        public async Task<List<GirisKaydi>> GununGirisleriAsync(DateOnly gun)
        {
            DateTime baslangic = gun.ToDateTime(TimeOnly.MinValue);
            DateTime bitis = baslangic.AddDays(1);
            List<GirisKaydi> liste = await girisler.BulAsync(g => g.GirisZamani >= baslangic && g.GirisZamani < bitis);
            return liste.OrderByDescending(g => g.GirisZamani).ToList();
        }

        public Task<List<GirisKaydi>> IceridekilerAsync()
        {
            return girisler.BulAsync(g => g.CikisZamani == null);
        }
    }
}
