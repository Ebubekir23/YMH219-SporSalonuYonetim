using SporSalonu.Business.Dogrulama;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.Business.Servisler
{
    // Paket satışı ve ödeme alma
    public class UyelikServisi
    {
        private readonly IUyeRepository uyeler;
        private readonly IUyelikRepository uyelikler;
        private readonly IRepository<UyelikPaketi> paketler;
        private readonly IRepository<Odeme> odemeler;
        private readonly Func<DateTime> simdi;

        public UyelikServisi(IUyeRepository uyeler, IUyelikRepository uyelikler, IRepository<UyelikPaketi> paketler,
            IRepository<Odeme> odemeler, Func<DateTime>? simdi = null)
        {
            this.uyeler = uyeler;
            this.uyelikler = uyelikler;
            this.paketler = paketler;
            this.odemeler = odemeler;
            this.simdi = simdi ?? (() => DateTime.Now);
        }

        public Task<List<UyelikPaketi>> AktifPaketlerAsync()
        {
            return paketler.BulAsync(p => p.Aktif);
        }

        public Task<List<Uyelik>> UyeninUyelikleriAsync(int uyeId)
        {
            return uyelikler.UyeninUyelikleriAsync(uyeId);
        }

        public Task<List<Uyelik>> TumunuGetirAsync()
        {
            return uyelikler.TumunuDetayliGetirAsync();
        }

        // Üyenin süresi devam eden bir üyeliği varsa yeni paket onun bitişinden sonraki gün başlar (uzatma)
        public async Task<Uyelik> SatAsync(int uyeId, int paketId, DateOnly istenenBaslangic)
        {
            Uye uye = await uyeler.GetirAsync(uyeId) ?? throw new KayitBulunamadiHatasi("Üye", uyeId);
            if (!uye.Aktif)
                throw new IsKuraliHatasi("Pasif üyeye paket satılamaz. Önce üyeyi aktif yapın.");

            UyelikPaketi paket = await paketler.GetirAsync(paketId) ?? throw new KayitBulunamadiHatasi("Paket", paketId);
            if (!paket.Aktif)
                throw new IsKuraliHatasi($"\"{paket.Ad}\" paketi artık satılmıyor.");

            DateOnly bugun = DateOnly.FromDateTime(simdi());
            if (istenenBaslangic < bugun)
                throw new DogrulamaHatasi("Başlangıç tarihi", "Üyelik geçmiş bir tarihte başlatılamaz.");

            DateOnly baslangic = istenenBaslangic;
            foreach (Uyelik mevcut in await uyelikler.UyeninUyelikleriAsync(uyeId))
            {
                if (mevcut.BitisTarihi >= baslangic)
                    baslangic = mevcut.BitisTarihi.AddDays(1);
            }

            Uyelik yeni = new Uyelik
            {
                UyeId = uyeId,
                PaketId = paketId,
                BaslangicTarihi = baslangic,
                BitisTarihi = baslangic.AddDays(paket.SureGun - 1),
                Fiyat = paket.Fiyat
            };
            await uyelikler.EkleAsync(yeni);
            return yeni;
        }

        // Taksitli ödeme olabilir; toplam ödeme satış fiyatını geçemez
        public async Task<Odeme> OdemeAlAsync(int uyelikId, decimal tutar, OdemeYontemi yontem, string? aciklama = null)
        {
            Dogrulayici.Pozitif(tutar, "Tutar");
            Uyelik uyelik = await uyelikler.OdemeleriyleGetirAsync(uyelikId) ?? throw new KayitBulunamadiHatasi("Üyelik", uyelikId);

            if (uyelik.KalanBorc == 0)
                throw new IsKuraliHatasi("Bu üyeliğin borcu yok.");
            if (tutar > uyelik.KalanBorc)
                throw new IsKuraliHatasi($"Ödeme kalan borçtan fazla olamaz. Kalan borç: {uyelik.KalanBorc:N2} TL");

            Odeme odeme = new Odeme
            {
                UyelikId = uyelikId,
                Tutar = tutar,
                Yontem = yontem,
                Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim(),
                Tarih = simdi()
            };
            await odemeler.EkleAsync(odeme);
            return odeme;
        }
    }
}
