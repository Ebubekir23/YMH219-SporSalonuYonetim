using System.Collections;
using DevExpress.Data;
using DevExpress.XtraEditors;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class GirisSatiri
    {
        public int UyeId { get; set; }
        public string AdSoyad { get; set; } = "";
        public string Telefon { get; set; } = "";
        public DateTime Giris { get; set; }
        public DateTime? Cikis { get; set; }
        public string Sure { get; set; } = "";
        public string Durum => Cikis == null ? "Salonda" : "Çıktı";
    }

    // Resepsiyon ekranı: üye seçilir, giriş veya çıkış yapılır. Tabloda seçilen günün hareketleri görünür.
    public class GirisCikisEkrani : ListeEkrani
    {
        private readonly SearchLookUpEdit cmbUye;
        private readonly DateEdit dtGun;

        public GirisCikisEkrani()
        {
            cmbUye = UsteEkle("Üye:", Kutular.UyeSecici(new List<Uye>()), 240);
            Dugme("Giriş yap", "outlook inspired/arrowright.svg", GirisYapAsync);
            Dugme("Çıkış yap", "outlook inspired/arrowleft.svg", CikisYapAsync);
            dtGun = UsteEkle("Gün:", Kutular.Tarih(DateOnly.FromDateTime(DateTime.Today)), 130);
            dtGun.EditValueChanged += async (s, e) => await YenileAsync();

            Toplam(Sutun("AdSoyad", "Üye", 180), SummaryItemType.Count, "{0} giriş");
            Sutun("Telefon", "Telefon", 120);
            Sutun("Giris", "Giriş", 130, "{0:dd.MM.yyyy HH:mm}");
            Sutun("Cikis", "Çıkış", 130, "{0:dd.MM.yyyy HH:mm}");
            Sutun("Sure", "Süre", 100);
            Sutun("Durum", "Durum", 100);
            Gorunum.RowCellStyle += (s, e) =>
            {
                if (e.Column.FieldName == "Durum" && Equals(e.CellValue, "Salonda"))
                    e.Appearance.ForeColor = Color.SeaGreen;
            };
        }

        public override string Baslik => "Giriş ve çıkış";

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            List<Uye> uyeler = await oturum.Uyeler.TumunuGetirAsync();
            Kutular.UyeleriDoldur(cmbUye, uyeler.Where(u => u.Aktif));
            Dictionary<int, Uye> sozluk = uyeler.ToDictionary(u => u.Id);

            List<GirisKaydi> kayitlar = await oturum.Girisler.GununGirisleriAsync(DateOnly.FromDateTime(dtGun.DateTime));
            // Bugüne bakılıyorsa dünden çıkış yapmayı unutanlar da görünsün ki çıkışları yapılabilsin
            if (dtGun.DateTime.Date == DateTime.Today)
                kayitlar = kayitlar.Union(await oturum.Girisler.IceridekilerAsync()).ToList();

            return kayitlar.Select(k => new GirisSatiri
            {
                UyeId = k.UyeId,
                AdSoyad = sozluk[k.UyeId].AdSoyad,
                Telefon = sozluk[k.UyeId].Telefon,
                Giris = k.GirisZamani,
                Cikis = k.CikisZamani,
                Sure = SureYaz((k.CikisZamani ?? DateTime.Now) - k.GirisZamani)
            }).ToList();
        }

        private static string SureYaz(TimeSpan sure)
        {
            return sure.TotalHours >= 1 ? $"{(int)sure.TotalHours} sa {sure.Minutes} dk" : $"{Math.Max(0, sure.Minutes)} dk";
        }

        private Task GirisYapAsync()
        {
            return IslemAsync(Kutular.SeciliId(cmbUye), "Önce giriş yapacak üyeyi seçin.", (o, id) => o.Girisler.GirisYapAsync(id));
        }

        // Üye kutusu boşsa tabloda seçili üyenin çıkışı yapılır
        private Task CikisYapAsync()
        {
            int? uyeId = Kutular.SeciliId(cmbUye) ?? (Gorunum.GetFocusedRow() as GirisSatiri)?.UyeId;
            return IslemAsync(uyeId, "Önce çıkış yapacak üyeyi seçin.", (o, id) => o.Girisler.CikisYapAsync(id));
        }

        private async Task IslemAsync(int? uyeId, string uyari, Func<Oturum, int, Task> islem)
        {
            if (uyeId == null)
            {
                Mesaj.Uyari(this, uyari);
                return;
            }
            if (await CalistirAsync(o => islem(o, uyeId.Value)))
            {
                cmbUye.EditValue = null;
                await YenileAsync();
            }
        }
    }
}
