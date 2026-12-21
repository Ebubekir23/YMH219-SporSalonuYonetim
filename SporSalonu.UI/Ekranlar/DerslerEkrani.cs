using System.Collections;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class DersSatiri
    {
        public DersSatiri(GrupDersi ders)
        {
            Ders = ders;
        }

        public GrupDersi Ders { get; }
        public string Gun => Metinler.Gun(Ders.Gun);
        public string Saat => $"{Ders.BaslangicSaati:HH\\:mm} - {Ders.BaslangicSaati.AddMinutes(Ders.SureDakika):HH\\:mm}";
        public string Ad => Ders.Ad;
        public string Antrenor => Ders.Antrenor.AdSoyad;
        public int Kontenjan => Ders.Kontenjan;
        public int Kayitli => Ders.Kayitlar.Count;
        public string Durum => Ders.DoluMu ? "Dolu" : $"{Ders.Kontenjan - Ders.Kayitlar.Count} boş yer";
    }

    // Haftalık ders programı. Altta seçili derse kayıtlı üyeler görünür.
    public class DerslerEkrani : ListeEkrani
    {
        private readonly SearchLookUpEdit cmbUye;
        private readonly GridControl kayitTablosu;
        private readonly GridView kayitGorunumu;

        public DerslerEkrani()
        {
            cmbUye = UsteEkle("Üye:", Kutular.UyeSecici(new List<Uye>()), 240);
            Dugme("Seçili derse kaydet", "outlook inspired/newcustomer.svg", UyeKaydetAsync);
            Dugme("Üyeyi dersten çıkar", "icon builder/actions_delete.svg", KaydiSilAsync);

            Toplam(Sutun("Gun", "Gün", 90), SummaryItemType.Count, "{0} ders");
            Sutun("Saat", "Saat", 100);
            Sutun("Ad", "Ders", 180);
            Sutun("Antrenor", "Antrenör", 140);
            Sutun("Kontenjan", "Kontenjan", 80);
            Toplam(Sutun("Kayitli", "Kayıtlı üye", 80), SummaryItemType.Sum, "{0} kayıt");
            Sutun("Durum", "Durum", 100);

            (kayitTablosu, kayitGorunumu) = KucukTablo("Derse kayıtlı üyeler");
            SutunEkle(kayitGorunumu, "AdSoyad", "Ad soyad", 200);
            SutunEkle(kayitGorunumu, "Telefon", "Telefon", 150);
            BolumEkle(kayitTablosu, DockStyle.Bottom, 200);
        }

        public override string Baslik => "Grup dersleri";
        public override bool YeniDestekleniyor => true;
        public override bool DuzenlemeDestekleniyor => true;
        public override bool SilmeDestekleniyor => true;

        private GrupDersi? Secili => (Gorunum.GetFocusedRow() as DersSatiri)?.Ders;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            // Üyeler aynı oturumda okunduğu için EF Core, ders kayıtlarındaki Uye alanını kendisi doldurur
            List<Uye> uyeler = await oturum.Uyeler.TumunuGetirAsync();
            Kutular.UyeleriDoldur(cmbUye, uyeler.Where(u => u.Aktif));
            return (await oturum.Dersler.HaftalikProgramAsync()).Select(d => new DersSatiri(d)).ToList();
        }

        protected override void SecimDegisti()
        {
            GrupDersi? ders = Secili;
            kayitTablosu.DataSource = ders?.Kayitlar.Select(k => k.Uye).OrderBy(u => u.Ad).ThenBy(u => u.Soyad).ToList();
            kayitGorunumu.ViewCaption = ders == null ? "Derse kayıtlı üyeler" : $"{ders.Ad} ({Metinler.Gun(ders.Gun)}) dersine kayıtlı üyeler";
        }

        public override Task YeniAsync()
        {
            return DersFormuAcAsync(null);
        }

        public override Task DuzenleAsync()
        {
            return Secili == null ? Task.CompletedTask : DersFormuAcAsync(Secili);
        }

        private async Task DersFormuAcAsync(GrupDersi? ders)
        {
            List<Antrenor> antrenorler = new List<Antrenor>();
            if (await CalistirAsync(async o => antrenorler = await o.Antrenorler.AktifleriGetirAsync()))
                await FormAcAsync(new DersForm(ders, antrenorler));
        }

        public override async Task SilAsync()
        {
            GrupDersi? ders = Secili;
            if (ders != null)
                await SilVeYenileAsync($"{Metinler.Gun(ders.Gun)} günkü {ders.Ad} dersi silinsin mi?\nDerse ait {ders.Kayitlar.Count} üye kaydı da silinir.",
                    o => o.Dersler.SilAsync(ders.Id));
        }

        private async Task UyeKaydetAsync()
        {
            int? uyeId = Kutular.SeciliId(cmbUye);
            GrupDersi? ders = Secili;
            if (uyeId == null || ders == null)
            {
                Mesaj.Uyari(this, "Önce tablodan dersi, yukarıdan üyeyi seçin.");
                return;
            }
            if (await CalistirAsync(o => o.Dersler.KayitOlAsync(uyeId.Value, ders.Id)))
            {
                cmbUye.EditValue = null;
                await YenileAsync();
            }
        }

        private async Task KaydiSilAsync()
        {
            GrupDersi? ders = Secili;
            if (ders == null || kayitGorunumu.GetFocusedRow() is not Uye uye)
            {
                Mesaj.Uyari(this, "Önce alttaki tablodan üyeyi seçin.");
                return;
            }
            await SilVeYenileAsync($"{uye.AdSoyad}, {ders.Ad} dersinden çıkarılsın mı?", o => o.Dersler.KaydiSilAsync(uye.Id, ders.Id));
        }
    }

    public class DersForm : KayitFormu
    {
        private readonly int dersId;
        private readonly TextEdit txtAd;
        private readonly ImageComboBoxEdit cmbAntrenor;
        private readonly ImageComboBoxEdit cmbGun;
        private readonly TimeEdit saatKutusu;
        private readonly SpinEdit spnSure;
        private readonly SpinEdit spnKontenjan;

        public DersForm(GrupDersi? ders, List<Antrenor> antrenorler) : base(ders == null ? "Yeni grup dersi" : "Ders düzenle - " + ders.Ad)
        {
            dersId = ders?.Id ?? 0;
            DayOfWeek[] gunler = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

            txtAd = Alan("Ders adı", Kutular.Metin(100));
            txtAd.Text = ders?.Ad ?? "";
            cmbAntrenor = Alan("Antrenör", Kutular.Secenek(antrenorler.Select(a => ($"{a.AdSoyad} ({a.Uzmanlik})", a.Id)), ders?.AntrenorId ?? 0));
            cmbGun = Alan("Gün", Kutular.Secenek(gunler.Select(g => (Metinler.Gun(g), g)), ders?.Gun ?? DayOfWeek.Monday));
            saatKutusu = new TimeEdit();
            saatKutusu.Properties.Mask.EditMask = "HH:mm";
            saatKutusu.Properties.Mask.UseMaskAsDisplayFormat = true;
            saatKutusu.Time = DateTime.Today.Add((ders?.BaslangicSaati ?? new TimeOnly(18, 0)).ToTimeSpan());
            Alan("Saat", saatKutusu);
            spnSure = Alan("Süre", Kutular.Sayi(0, 600, ders?.SureDakika ?? 60));
            spnKontenjan = Alan("Kontenjan", Kutular.Sayi(0, 1000, ders?.Kontenjan ?? 12));
            Bilgi("Süre dakika cinsindendir. Dersler 06:00 - 23:00 arasında olabilir.");
        }

        protected override async Task KaydetAsync(Oturum oturum)
        {
            GrupDersi ders = new GrupDersi
            {
                Id = dersId,
                Ad = txtAd.Text,
                AntrenorId = ZorunluSecim(cmbAntrenor, "Antrenör"),
                Gun = (DayOfWeek)cmbGun.EditValue,
                BaslangicSaati = TimeOnly.FromDateTime(saatKutusu.Time),
                SureDakika = (int)spnSure.Value,
                Kontenjan = (int)spnKontenjan.Value
            };
            if (dersId == 0)
                await oturum.Dersler.EkleAsync(ders);
            else
                await oturum.Dersler.GuncelleAsync(ders);
        }
    }
}
