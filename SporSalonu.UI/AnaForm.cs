using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using SporSalonu.UI.Altyapi;
using SporSalonu.UI.Ekranlar;

namespace SporSalonu.UI
{
    // Ana pencere: üstte Ribbon menü, ortada sekmeler hâlinde açılan ekranlar, altta durum çubuğu
    public partial class AnaForm : RibbonForm
    {
        public AnaForm()
        {
            InitializeComponent();

            Ikonlar.Ata(btnOzet, "business objects/bo_dashboard.svg");
            Ikonlar.Ata(btnUyeler, "outlook inspired/customers.svg");
            Ikonlar.Ata(btnUyelikler, "icon builder/business_creditcard.svg");
            Ikonlar.Ata(btnPaketler, "business objects/bo_price.svg");
            Ikonlar.Ata(btnGirisCikis, "icon builder/actions_clock.svg");
            Ikonlar.Ata(btnDersler, "scheduling/calendar.svg");
            Ikonlar.Ata(btnAntrenorler, "outlook inspired/employees.svg");
            Ikonlar.Ata(btnOlcumler, "icon builder/business_linearchart.svg");
            Ikonlar.Ata(btnProgram, "icon builder/business_idea.svg");
            Ikonlar.Ata(btnRaporlar, "business objects/bo_report.svg");
            Ikonlar.Ata(btnPdf, "export/exporttopdf.svg");
            Ikonlar.Ata(btnYeni, "actions/new.svg");
            Ikonlar.Ata(btnDuzenle, "icon builder/actions_edit.svg");
            Ikonlar.Ata(btnSil, "icon builder/actions_delete.svg");
            Ikonlar.Ata(btnYenile, "icon builder/actions_refresh.svg");
            Ikonlar.Ata(btnExcel, "export/exporttoxlsx.svg");
            Ikonlar.Ata(btnOrnekVeri, "actions/open.svg");
            Ikonlar.Ata(btnKoyuTema, "icon builder/weather_moon.svg");
        }

        private void AnaForm_Load(object? sender, EventArgs e)
        {
            lblTarih.Caption = DateTime.Today.ToString("d MMMM yyyy, dddd");
            EkraniAc<OzetEkrani>();
            KayitDugmeleriniGuncelle();
        }

        // Ekran zaten açıksa o sekmeye geçer, değilse yeni sekme açar (generic metot)
        private T EkraniAc<T>() where T : Form, new()
        {
            foreach (Form acik in MdiChildren)
            {
                if (acik is T mevcut)
                {
                    mevcut.Activate();
                    return mevcut;
                }
            }

            T ekran = new T { MdiParent = this };
            if (ekran is IKayitEkrani kayitEkrani)
                kayitEkrani.DurumDegisti += (s, e) => KayitDugmeleriniGuncelle();
            ekran.FormClosed += (s, e) => KayitDugmeleriniGuncelle();
            ekran.Show();
            return ekran;
        }

        private IKayitEkrani? AktifKayitEkrani
        {
            get { return ActiveMdiChild as IKayitEkrani; }
        }

        private void KayitDugmeleriniGuncelle()
        {
            IKayitEkrani? ekran = AktifKayitEkrani;
            btnYeni.Enabled = ekran != null && ekran.YeniDestekleniyor;
            btnDuzenle.Enabled = ekran != null && ekran.DuzenlemeDestekleniyor && ekran.SecimVar;
            btnSil.Enabled = ekran != null && ekran.SilmeDestekleniyor && ekran.SecimVar;
            btnYenile.Enabled = ActiveMdiChild is IKayitEkrani or OzetEkrani;
            btnExcel.Enabled = ekran != null;
            btnPdf.Enabled = ekran != null;
            lblDurum.Caption = ActiveMdiChild?.Text ?? "Hazır";
        }

        private void sekmeYonetici_SelectedPageChanged(object? sender, EventArgs e)
        {
            KayitDugmeleriniGuncelle();
        }

        private void btnOzet_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<OzetEkrani>();
        }

        private void btnUyeler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<UyelerEkrani>();
        }

        private void btnUyelikler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<UyeliklerEkrani>();
        }

        private void btnPaketler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<PaketlerEkrani>();
        }

        private void btnGirisCikis_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<GirisCikisEkrani>();
        }

        private void btnDersler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<DerslerEkrani>();
        }

        private void btnAntrenorler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<AntrenorlerEkrani>();
        }

        private void btnOlcumler_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<OlcumlerEkrani>();
        }

        private void btnProgram_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<ProgramEkrani>();
        }

        private void btnRaporlar_ItemClick(object? sender, ItemClickEventArgs e)
        {
            EkraniAc<RaporlarEkrani>();
        }

        private async void btnYeni_ItemClick(object? sender, ItemClickEventArgs e)
        {
            if (AktifKayitEkrani != null)
                await AktifKayitEkrani.YeniAsync();
        }

        private async void btnDuzenle_ItemClick(object? sender, ItemClickEventArgs e)
        {
            if (AktifKayitEkrani != null)
                await AktifKayitEkrani.DuzenleAsync();
        }

        private async void btnSil_ItemClick(object? sender, ItemClickEventArgs e)
        {
            if (AktifKayitEkrani != null)
                await AktifKayitEkrani.SilAsync();
        }

        private async void btnYenile_ItemClick(object? sender, ItemClickEventArgs e)
        {
            if (AktifKayitEkrani != null)
                await AktifKayitEkrani.YenileAsync();
            else if (ActiveMdiChild is OzetEkrani ozet)
                await ozet.YukleAsync();
        }

        private void btnKoyuTema_CheckedChanged(object? sender, ItemClickEventArgs e)
        {
            Tema.Uygula(btnKoyuTema.Checked);
        }

        private async void btnOrnekVeri_ItemClick(object? sender, ItemClickEventArgs e)
        {
            if (!Mesaj.Onay(this, "Boş veritabanına demo için örnek üyeler, üyelikler, ödemeler, dersler, girişler ve ölçümler eklensin mi?"))
                return;

            btnOrnekVeri.Enabled = false;
            UseWaitCursor = true;
            try
            {
                Progress<string> ilerleme = new Progress<string>(m => lblDurum.Caption = "Örnek veri: " + m);
                string sonuc = await new OrnekVeri(DateTime.Now).OlusturAsync(ilerleme);
                lblDurum.Caption = "Örnek veri yüklendi";
                Mesaj.Bilgi(this, sonuc);

                // Açık ekranlar yeni verileri göstersin
                foreach (Form ekran in MdiChildren)
                {
                    if (ekran is IKayitEkrani kayitEkrani)
                        await kayitEkrani.YenileAsync();
                    else if (ekran is OzetEkrani ozet)
                        await ozet.YukleAsync();
                }
            }
            catch (Exception hata)
            {
                lblDurum.Caption = "Örnek veri yüklenemedi";
                Mesaj.Hata(this, hata);
            }
            finally
            {
                UseWaitCursor = false;
                btnOrnekVeri.Enabled = true;
            }
        }

        private void btnExcel_ItemClick(object? sender, ItemClickEventArgs e)
        {
            DosyayaAktar("Excel dosyası (*.xlsx)|*.xlsx", "xlsx", (ekran, yol) => ekran.DisaAktar(yol));
        }

        private void btnPdf_ItemClick(object? sender, ItemClickEventArgs e)
        {
            DosyayaAktar("PDF dosyası (*.pdf)|*.pdf", "pdf", (ekran, yol) => ekran.PdfAktar(yol));
        }

        private void DosyayaAktar(string filtre, string uzanti, Action<IKayitEkrani, string> aktar)
        {
            IKayitEkrani? ekran = AktifKayitEkrani;
            if (ekran == null)
                return;

            using SaveFileDialog pencere = new SaveFileDialog
            {
                Filter = filtre,
                FileName = $"{ekran.Baslik}_{DateTime.Now:yyyyMMdd_HHmm}.{uzanti}"
            };
            if (pencere.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                aktar(ekran, pencere.FileName);
                lblDurum.Caption = "Kaydedildi: " + pencere.FileName;
            }
            catch (Exception hata) when (hata is System.IO.IOException or UnauthorizedAccessException)
            {
                Mesaj.Uyari(this, "Dosya kaydedilemedi. Dosya başka bir programda açıksa kapatıp tekrar deneyin.\n\n" + hata.Message);
            }
            catch (Exception hata)
            {
                Mesaj.Hata(this, hata);
            }
        }
    }
}
