using SporSalonu.Business.Dogrulama;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.Business.Servisler
{
    // Satılan üyelik paketlerinin tanımı. Fiyat değişikliği yalnızca yeni satışları etkiler;
    // eski üyeliklerde satış anındaki fiyat saklıdır (Uyelik.Fiyat).
    public class PaketServisi
    {
        private readonly IRepository<UyelikPaketi> paketler;
        private readonly IUyelikRepository uyelikler;

        public PaketServisi(IRepository<UyelikPaketi> paketler, IUyelikRepository uyelikler)
        {
            this.paketler = paketler;
            this.uyelikler = uyelikler;
        }

        public async Task<List<UyelikPaketi>> TumunuGetirAsync()
        {
            return (await paketler.TumunuGetirAsync()).OrderByDescending(p => p.Aktif).ThenBy(p => p.SureGun).ThenBy(p => p.Fiyat).ToList();
        }

        public async Task<UyelikPaketi> EkleAsync(UyelikPaketi paket)
        {
            await DogrulaAsync(paket);
            await paketler.EkleAsync(paket);
            return paket;
        }

        public async Task GuncelleAsync(UyelikPaketi paket)
        {
            if (!await paketler.VarMiAsync(p => p.Id == paket.Id))
                throw new KayitBulunamadiHatasi("Paket", paket.Id);

            await DogrulaAsync(paket);
            await paketler.GuncelleAsync(paket);
        }

        // Satılmış paket silinemez, çünkü geçmiş üyelikler ona bağlıdır; satıştan kaldırılabilir
        public async Task SilAsync(int id)
        {
            UyelikPaketi paket = await paketler.GetirAsync(id) ?? throw new KayitBulunamadiHatasi("Paket", id);
            if (await uyelikler.VarMiAsync(u => u.PaketId == id))
                throw new IsKuraliHatasi($"\"{paket.Ad}\" paketi daha önce satılmış, silinemez. Düzenle ekranından satıştan kaldırabilirsiniz.");
            await paketler.SilAsync(paket);
        }

        private async Task DogrulaAsync(UyelikPaketi paket)
        {
            paket.Ad = Dogrulayici.ZorunluMetin(paket.Ad, "Paket adı", 50);
            if (paket.SureGun < 1 || paket.SureGun > 1095)
                throw new DogrulamaHatasi("Süre (gün)", "Paket süresi 1 ile 1095 gün (3 yıl) arasında olmalı.");
            Dogrulayici.Pozitif(paket.Fiyat, "Fiyat");
            paket.Aciklama = string.IsNullOrWhiteSpace(paket.Aciklama) ? null : Dogrulayici.ZorunluMetin(paket.Aciklama, "Açıklama", 200);

            string ad = paket.Ad.ToLower();
            if (await paketler.VarMiAsync(p => p.Ad.ToLower() == ad && p.Id != paket.Id))
                throw new IsKuraliHatasi($"\"{paket.Ad}\" adında başka bir paket var.");
        }
    }
}
