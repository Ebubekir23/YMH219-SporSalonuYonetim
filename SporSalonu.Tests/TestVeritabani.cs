using Npgsql;
using SporSalonu.Business.Servisler;
using SporSalonu.Core.Varliklar;
using SporSalonu.Data;
using SporSalonu.Data.Depolar;
using SporSalonu.Data.Yapilandirma;
using Microsoft.EntityFrameworkCore;

namespace SporSalonu.Tests
{
    // Testler asıl veritabanına dokunmaz: aynı sunucuda ayrı bir "sporsalonu_test" veritabanı
    // her test çalıştırmasında silinip migration'larla baştan kurulur.
    public class TestVeritabani
    {
        public static readonly DateTime Simdi = new DateTime(2026, 12, 3, 10, 0, 0);
        public static DateOnly Bugun => DateOnly.FromDateTime(Simdi);

        private readonly string baglanti;
        private int telefonSayaci = 1000000;

        public TestVeritabani()
        {
            NpgsqlConnectionStringBuilder b = new NpgsqlConnectionStringBuilder(AyarOkuyucu.BaglantiDizesi());
            b.Database = b.Database + "_test";
            baglanti = b.ConnectionString;

            using SporSalonuDbContext baglam = YeniBaglam();
            baglam.Database.EnsureDeleted();
            baglam.Database.Migrate();
        }

        public SporSalonuDbContext YeniBaglam()
        {
            return new SporSalonuDbContext(baglanti);
        }

        // Her test kendi üyesini oluşturduğu için telefonlar çakışmasın
        public string YeniTelefon()
        {
            return "0532" + Interlocked.Increment(ref telefonSayaci).ToString("0000000");
        }

        public Uye OrnekUye(string ad = "Ali", string soyad = "Kaya")
        {
            return new Uye
            {
                Ad = ad,
                Soyad = soyad,
                Telefon = YeniTelefon(),
                DogumTarihi = new DateOnly(2000, 5, 10),
                Cinsiyet = Cinsiyet.Erkek
            };
        }

        public ServisSeti Servisler(SporSalonuDbContext baglam)
        {
            return new ServisSeti(baglam, () => Simdi);
        }

        // Raporlar tarihe bağlı olduğu için bazı testler saati kendisi belirler
        public ServisSeti Servisler(SporSalonuDbContext baglam, DateTime saat)
        {
            return new ServisSeti(baglam, () => saat);
        }

        public Antrenor OrnekAntrenor(string ad = "Mehmet", string soyad = "Yıldız")
        {
            return new Antrenor
            {
                Ad = ad,
                Soyad = soyad,
                Telefon = YeniTelefon(),
                Uzmanlik = "Fitness",
                IseBaslamaTarihi = new DateOnly(2024, 1, 1)
            };
        }
    }

    // Testlerde servisleri aynı bağlam ve sabit saatle kurar
    public class ServisSeti
    {
        public UyeServisi Uye { get; }
        public UyelikServisi Uyelik { get; }
        public PaketServisi Paket { get; }
        public GirisServisi Giris { get; }
        public AntrenorServisi Antrenor { get; }
        public GrupDersiServisi Ders { get; }
        public OlcumServisi Olcum { get; }
        public RaporServisi Rapor { get; }

        public ServisSeti(SporSalonuDbContext baglam, Func<DateTime> saat)
        {
            UyeRepository uyeler = new UyeRepository(baglam);
            Repository<Antrenor> antrenorler = new Repository<Antrenor>(baglam);
            GrupDersiRepository dersler = new GrupDersiRepository(baglam);

            Uye = new UyeServisi(uyeler, saat);
            Uyelik = new UyelikServisi(uyeler, new UyelikRepository(baglam), new Repository<UyelikPaketi>(baglam), new Repository<Odeme>(baglam), saat);
            Paket = new PaketServisi(new Repository<UyelikPaketi>(baglam), new UyelikRepository(baglam));
            Giris = new GirisServisi(uyeler, new Repository<GirisKaydi>(baglam), saat);
            Antrenor = new AntrenorServisi(antrenorler, dersler, saat);
            Ders = new GrupDersiServisi(dersler, new Repository<DersKaydi>(baglam), antrenorler, uyeler, saat);
            Olcum = new OlcumServisi(new Repository<Olcum>(baglam), uyeler, saat);
            Rapor = new RaporServisi(new RaporRepository(baglam), saat);
        }
    }

    [CollectionDefinition("Veritabani")]
    public class VeritabaniKoleksiyonu : ICollectionFixture<TestVeritabani>
    {
    }
}
