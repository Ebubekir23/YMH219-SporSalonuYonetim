using SporSalonu.Business.Dogrulama;
using SporSalonu.Core.Arayuzler;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.Business.Servisler
{
    // Haftalık grup dersleri (pilates, spinning...) ve üyelerin derslere kaydı
    public class GrupDersiServisi
    {
        private static readonly TimeOnly AcilisSaati = new TimeOnly(6, 0);
        private static readonly TimeOnly KapanisSaati = new TimeOnly(23, 0);

        private readonly IGrupDersiRepository dersler;
        private readonly IRepository<DersKaydi> kayitlar;
        private readonly IRepository<Antrenor> antrenorler;
        private readonly IUyeRepository uyeler;
        private readonly Func<DateTime> simdi;

        public GrupDersiServisi(IGrupDersiRepository dersler, IRepository<DersKaydi> kayitlar, IRepository<Antrenor> antrenorler,
            IUyeRepository uyeler, Func<DateTime>? simdi = null)
        {
            this.dersler = dersler;
            this.kayitlar = kayitlar;
            this.antrenorler = antrenorler;
            this.uyeler = uyeler;
            this.simdi = simdi ?? (() => DateTime.Now);
        }

        public Task<List<GrupDersi>> HaftalikProgramAsync()
        {
            return dersler.HaftalikProgramAsync();
        }

        public async Task<GrupDersi> DetayliGetirAsync(int id)
        {
            return await dersler.DetayliGetirAsync(id) ?? throw new KayitBulunamadiHatasi("Grup dersi", id);
        }

        public async Task<GrupDersi> EkleAsync(GrupDersi ders)
        {
            await DogrulaAsync(ders);
            await dersler.EkleAsync(ders);
            return ders;
        }

        public async Task GuncelleAsync(GrupDersi ders)
        {
            GrupDersi mevcut = await DetayliGetirAsync(ders.Id);
            await DogrulaAsync(ders);

            if (ders.Kontenjan < mevcut.Kayitlar.Count)
                throw new IsKuraliHatasi($"Bu derse {mevcut.Kayitlar.Count} üye kayıtlı, kontenjan bundan az olamaz.");

            mevcut.Ad = ders.Ad;
            mevcut.AntrenorId = ders.AntrenorId;
            mevcut.Gun = ders.Gun;
            mevcut.BaslangicSaati = ders.BaslangicSaati;
            mevcut.SureDakika = ders.SureDakika;
            mevcut.Kontenjan = ders.Kontenjan;
            await dersler.GuncelleAsync(mevcut);
        }

        // Kayıtlar da silinir (cascade)
        public async Task SilAsync(int id)
        {
            GrupDersi ders = await dersler.GetirAsync(id) ?? throw new KayitBulunamadiHatasi("Grup dersi", id);
            await dersler.SilAsync(ders);
        }

        public async Task<DersKaydi> KayitOlAsync(int uyeId, int dersId)
        {
            Uye uye = await uyeler.DetayliGetirAsync(uyeId) ?? throw new KayitBulunamadiHatasi("Üye", uyeId);
            GrupDersi ders = await DetayliGetirAsync(dersId);

            if (!uye.Aktif || uye.AktifUyelik(DateOnly.FromDateTime(simdi())) == null)
                throw new IsKuraliHatasi($"{uye.AdSoyad} için geçerli bir üyelik yok, derse kaydedilemez.");
            if (ders.Kayitlar.Any(k => k.UyeId == uyeId))
                throw new IsKuraliHatasi($"{uye.AdSoyad} bu derse zaten kayıtlı.");
            if (ders.DoluMu)
                throw new IsKuraliHatasi($"{ders.Ad} dersinin kontenjanı dolu ({ders.Kontenjan} kişi).");

            foreach (GrupDersi diger in await dersler.UyeninDersleriAsync(uyeId))
            {
                if (Cakisiyor(diger, ders))
                    throw new IsKuraliHatasi($"Bu ders, üyenin kayıtlı olduğu {diger.Ad} dersiyle aynı saate denk geliyor.");
            }

            DersKaydi kayit = new DersKaydi { UyeId = uyeId, GrupDersiId = dersId };
            await kayitlar.EkleAsync(kayit);
            return kayit;
        }

        public async Task KaydiSilAsync(int uyeId, int dersId)
        {
            List<DersKaydi> bulunan = await kayitlar.BulAsync(k => k.UyeId == uyeId && k.GrupDersiId == dersId);
            if (bulunan.Count == 0)
                throw new IsKuraliHatasi("Üye bu derse kayıtlı değil.");
            await kayitlar.SilAsync(bulunan[0]);
        }

        private async Task DogrulaAsync(GrupDersi ders)
        {
            ders.Ad = Dogrulayici.ZorunluMetin(ders.Ad, "Ders adı", 50);

            if (ders.SureDakika < 15 || ders.SureDakika > 180)
                throw new DogrulamaHatasi("Süre", "Ders süresi 15 ile 180 dakika arasında olmalı.");
            if (ders.Kontenjan < 1 || ders.Kontenjan > 100)
                throw new DogrulamaHatasi("Kontenjan", "Kontenjan 1 ile 100 arasında olmalı.");

            // Ders salonun açık olduğu saatlerde başlayıp bitmeli (gece yarısını geçemez)
            TimeOnly bitis = ders.BaslangicSaati.AddMinutes(ders.SureDakika);
            if (ders.BaslangicSaati < AcilisSaati || bitis > KapanisSaati || bitis < ders.BaslangicSaati)
                throw new DogrulamaHatasi("Saat", "Ders 06:00 - 23:00 saatleri arasında olmalı.");

            Antrenor antrenor = await antrenorler.GetirAsync(ders.AntrenorId) ?? throw new KayitBulunamadiHatasi("Antrenör", ders.AntrenorId);
            if (!antrenor.Aktif)
                throw new IsKuraliHatasi($"{antrenor.AdSoyad} pasif durumda, derse atanamaz.");

            // Aynı antrenörün aynı saatte iki dersi olamaz
            int antrenorId = ders.AntrenorId;
            DayOfWeek gun = ders.Gun;
            List<GrupDersi> ayniGun = await dersler.BulAsync(d => d.AntrenorId == antrenorId && d.Gun == gun && d.Id != ders.Id);
            GrupDersi? cakisan = ayniGun.FirstOrDefault(d => Cakisiyor(d, ders));
            if (cakisan != null)
                throw new IsKuraliHatasi($"{antrenor.AdSoyad} bu saatte {cakisan.Ad} dersine giriyor ({cakisan.BaslangicSaati:HH\\:mm}).");
        }

        private static bool Cakisiyor(GrupDersi a, GrupDersi b)
        {
            if (a.Gun != b.Gun)
                return false;
            TimeOnly aBitis = a.BaslangicSaati.AddMinutes(a.SureDakika);
            TimeOnly bBitis = b.BaslangicSaati.AddMinutes(b.SureDakika);
            return a.BaslangicSaati < bBitis && b.BaslangicSaati < aBitis;
        }
    }
}
