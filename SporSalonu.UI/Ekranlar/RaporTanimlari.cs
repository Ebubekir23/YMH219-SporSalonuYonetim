using System.Collections;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    // Toplam: sütunun altında toplam gösterilsin mi
    public record SutunTanimi(string Alan, string Baslik, int Genislik = 100, string? Bicim = null, bool Toplam = false);

    public record GrafikTanimi(string Arguman, string Deger, string Baslik);

    // Her rapor bu soyut sınıftan türer. Rapor ekranı hangi raporun seçildiğini bilmez;
    // yalnızca bu üyeleri çağırır (çok biçimlilik). Yeni rapor eklemek için yeni bir sınıf yazmak yeterlidir.
    public abstract class RaporTanimi
    {
        protected const string Para = "{0:N2} ₺";

        public abstract string Ad { get; }
        public abstract IReadOnlyList<SutunTanimi> Sutunlar { get; }
        public abstract Task<IList> GetirAsync(Oturum oturum);

        // Grafiği olmayan raporlarda null kalır
        public virtual GrafikTanimi? Grafik => null;
    }

    public class AylikGelirRaporu : RaporTanimi
    {
        private readonly int yil;

        public AylikGelirRaporu(int yil)
        {
            this.yil = yil;
        }

        public override string Ad => $"Aylık gelir ({yil})";
        public override IReadOnlyList<SutunTanimi> Sutunlar { get; } = new[]
        {
            new SutunTanimi("AyAdi", "Ay"),
            new SutunTanimi("OdemeSayisi", "Ödeme sayısı", 90, null, true),
            new SutunTanimi("Nakit", "Nakit", 100, Para, true),
            new SutunTanimi("KrediKarti", "Kredi kartı", 100, Para, true),
            new SutunTanimi("Havale", "Havale", 100, Para, true),
            new SutunTanimi("Toplam", "Toplam", 110, Para, true)
        };
        public override GrafikTanimi Grafik => new GrafikTanimi("AyAdi", "Toplam", "Toplam gelir (TL)");
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.AylikGelirAsync(yil);
    }

    public class BorcluUyelerRaporu : RaporTanimi
    {
        public override string Ad => "Borçlu üyeler";
        public override IReadOnlyList<SutunTanimi> Sutunlar { get; } = new[]
        {
            new SutunTanimi("AdSoyad", "Üye", 160),
            new SutunTanimi("Telefon", "Telefon", 110),
            new SutunTanimi("Paket", "Paket"),
            new SutunTanimi("BitisTarihi", "Üyelik bitişi", 90),
            new SutunTanimi("Fiyat", "Fiyat", 100, Para, true),
            new SutunTanimi("Odenen", "Ödenen", 100, Para, true),
            new SutunTanimi("KalanBorc", "Kalan borç", 100, Para, true),
            new SutunTanimi("SonOdemeTarihi", "Son ödeme", 100, "{0:dd.MM.yyyy}")
        };
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.BorcluUyelerAsync();
    }

    // Bitecek ve bitmiş üyelikler aynı sütunları kullanır
    public abstract class UyelikBitisRaporu : RaporTanimi
    {
        public override IReadOnlyList<SutunTanimi> Sutunlar { get; } = new[]
        {
            new SutunTanimi("AdSoyad", "Üye", 170),
            new SutunTanimi("Telefon", "Telefon", 120),
            new SutunTanimi("Paket", "Son paket", 120),
            new SutunTanimi("BitisTarihi", "Bitiş tarihi", 100),
            new SutunTanimi("Durum", "Durum", 130)
        };
    }

    public class BitecekUyeliklerRaporu : UyelikBitisRaporu
    {
        public override string Ad => "7 gün içinde bitecek üyelikler";
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.BitmekUzereOlanlarAsync();
    }

    public class BitenUyeliklerRaporu : UyelikBitisRaporu
    {
        public override string Ad => "Son 30 günde biten üyelikler";
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.SuresiBitenlerAsync();
    }

    public class DersDolulukRaporu : RaporTanimi
    {
        public override string Ad => "Grup dersi doluluğu";
        public override IReadOnlyList<SutunTanimi> Sutunlar { get; } = new[]
        {
            new SutunTanimi("Ders", "Ders", 170),
            new SutunTanimi("GunAdi", "Gün"),
            new SutunTanimi("BaslangicSaati", "Saat", 70, "{0:HH:mm}"),
            new SutunTanimi("Antrenor", "Antrenör", 140),
            new SutunTanimi("Kontenjan", "Kontenjan", 80, null, true),
            new SutunTanimi("KayitliUye", "Kayıtlı", 80, null, true),
            new SutunTanimi("BosYer", "Boş yer", 80, null, true),
            new SutunTanimi("DolulukYuzdesi", "Doluluk", 80, "%{0:N1}")
        };
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.DersDolulukAsync();
    }

    public class SaatlikYogunlukRaporu : RaporTanimi
    {
        public override string Ad => "Saatlik yoğunluk (son 30 gün)";
        public override IReadOnlyList<SutunTanimi> Sutunlar { get; } = new[]
        {
            new SutunTanimi("SaatAraligi", "Saat aralığı", 130),
            new SutunTanimi("GirisSayisi", "Giriş sayısı", 100, null, true),
            new SutunTanimi("GunlukOrtalama", "Günlük ortalama", 120, "{0:N2}")
        };
        public override GrafikTanimi Grafik => new GrafikTanimi("SaatAraligi", "GirisSayisi", "Giriş sayısı");
        public override async Task<IList> GetirAsync(Oturum oturum) => await oturum.Raporlar.SaatlikYogunlukAsync();
    }
}
