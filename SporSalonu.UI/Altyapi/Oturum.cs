using SporSalonu.Business.Servisler;
using SporSalonu.Business.YapayZeka;
using SporSalonu.Core.Varliklar;
using SporSalonu.Data;
using SporSalonu.Data.Depolar;

namespace SporSalonu.UI.Altyapi
{
    // Ekranların kullandığı servisleri tek bir veritabanı bağlantısı (DbContext) üzerinden kurar.
    // Her işlem için yeni bir oturum açılır ve "using" ile kapatılır; böylece ekranlar
    // birbirinin değişiklik takibini etkilemez ve her seferinde güncel veri okunur.
    //
    //   using Oturum oturum = new Oturum();
    //   List<Uye> uyeler = await oturum.Uyeler.TumunuGetirAsync();
    public sealed class Oturum : IDisposable
    {
        private readonly SporSalonuDbContext baglam;

        public UyeServisi Uyeler { get; }
        public UyelikServisi Uyelikler { get; }
        public PaketServisi Paketler { get; }
        public GirisServisi Girisler { get; }
        public AntrenorServisi Antrenorler { get; }
        public GrupDersiServisi Dersler { get; }
        public OlcumServisi Olcumler { get; }
        public RaporServisi Raporlar { get; }
        public AntrenmanProgramiServisi Programlar { get; }

        // saat: işlemlerin hangi tarihte yapılmış sayılacağı (örnek veri üretirken geçmiş tarihler verilir)
        public Oturum(Func<DateTime>? saat = null)
        {
            baglam = new SporSalonuDbContext();

            UyeRepository uyeRepo = new UyeRepository(baglam);
            Repository<Antrenor> antrenorRepo = new Repository<Antrenor>(baglam);
            GrupDersiRepository dersRepo = new GrupDersiRepository(baglam);

            Uyeler = new UyeServisi(uyeRepo, saat);
            Uyelikler = new UyelikServisi(uyeRepo, new UyelikRepository(baglam), new Repository<UyelikPaketi>(baglam), new Repository<Odeme>(baglam), saat);
            Paketler = new PaketServisi(new Repository<UyelikPaketi>(baglam), new UyelikRepository(baglam));
            Girisler = new GirisServisi(uyeRepo, new Repository<GirisKaydi>(baglam), saat);
            Antrenorler = new AntrenorServisi(antrenorRepo, dersRepo, saat);
            Dersler = new GrupDersiServisi(dersRepo, new Repository<DersKaydi>(baglam), antrenorRepo, uyeRepo, saat);
            Olcumler = new OlcumServisi(new Repository<Olcum>(baglam), uyeRepo, saat);
            Raporlar = new RaporServisi(new RaporRepository(baglam), saat);
            Programlar = new AntrenmanProgramiServisi(uyeRepo, new Repository<AntrenmanProgrami>(baglam), Olcumler, new AyarliGemini(), saat);
        }

        public void Dispose()
        {
            baglam.Dispose();
        }
    }
}
