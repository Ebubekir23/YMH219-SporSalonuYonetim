using System.Collections;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace SporSalonu.UI.Altyapi
{
    // Tablolu ekranların ortak atası (soyut sınıf). Tablo, üst araç paneli, yenileme, Excel/PDF ve hata
    // yakalama burada bir kez yazılır; türeyen ekran yalnızca sütunlarını ve verisini tanımlar.
    public abstract class ListeEkrani : XtraForm, IKayitEkrani
    {
        protected readonly GridControl Tablo = new GridControl();
        protected readonly GridView Gorunum;
        protected readonly FlowLayoutPanel UstPanel = new FlowLayoutPanel();
        private bool yukleniyor;
        private Control? altBolum;
        private int altBolumBoyu;

        public event EventHandler? DurumDegisti;

        protected ListeEkrani()
        {
            Text = Baslik;
            Gorunum = new GridView(Tablo);
            Tablo.MainView = Gorunum;
            Tablo.Dock = DockStyle.Fill;
            TabloyuAyarla(Gorunum);
            Gorunum.OptionsView.ShowFooter = true;
            Gorunum.OptionsFind.AlwaysVisible = true;
            Gorunum.FocusedRowObjectChanged += (s, e) =>
            {
                if (!yukleniyor)
                    SecimiBildir();
            };
            Gorunum.DoubleClick += async (s, e) =>
            {
                Point yer = Tablo.PointToClient(MousePosition);
                if (Gorunum.CalcHitInfo(yer).InRow)
                    await DuzenleAsync();
            };

            UstPanel.Dock = DockStyle.Top;
            UstPanel.AutoSize = true;
            UstPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            UstPanel.Padding = new Padding(Kutular.Px(6));

            Controls.Add(Tablo);
            Controls.Add(UstPanel);
        }

        public abstract string Baslik { get; }
        protected abstract Task<IList> SatirlariGetirAsync(Oturum oturum);

        public virtual bool YeniDestekleniyor => false;
        public virtual bool DuzenlemeDestekleniyor => false;
        public virtual bool SilmeDestekleniyor => false;
        public bool SecimVar => Gorunum.GetFocusedRow() != null;

        public virtual Task YeniAsync() => Task.CompletedTask;
        public virtual Task DuzenleAsync() => Task.CompletedTask;
        public virtual Task SilAsync() => Task.CompletedTask;

        // Tablodaki seçim değişince (alt tablo, metin kutusu vb. güncellemek için) ezilebilir
        protected virtual void SecimDegisti()
        {
        }

        protected override async void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            await YenileAsync();
        }

        // Küçük ekranda alt bölüm tabloyu ezmesin: yüksekliği sekmenin beşte ikisini geçmez
        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            if (altBolum != null)
                altBolum.Height = Math.Min(altBolumBoyu, ClientSize.Height * 2 / 5);
        }

        public async Task YenileAsync()
        {
            int satir = Gorunum.FocusedRowHandle;
            await CalistirAsync(async oturum =>
            {
                IList veri = await SatirlariGetirAsync(oturum);
                yukleniyor = true;
                Tablo.DataSource = veri;
                if (satir > 0 && satir < Gorunum.DataRowCount)
                    Gorunum.FocusedRowHandle = satir;
            });
            yukleniyor = false;
            if (!IsDisposed)
                SecimiBildir();
        }

        private void SecimiBildir()
        {
            SecimDegisti();
            DurumDegisti?.Invoke(this, EventArgs.Empty);
        }

        // Veritabanı işini çalıştırır; hata olursa anlaşılır mesaj gösterip false döner
        protected async Task<bool> CalistirAsync(Func<Oturum, Task> islem)
        {
            UseWaitCursor = true;
            try
            {
                using Oturum oturum = new Oturum();
                await islem(oturum);
                return true;
            }
            catch (Exception) when (IsDisposed)
            {
                return false; // cevap gelmeden sekme kapatılmış
            }
            catch (Exception hata)
            {
                Mesaj.Hata(this, hata);
                return false;
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        protected async Task SilVeYenileAsync(string soru, Func<Oturum, Task> sil)
        {
            if (Mesaj.Onay(this, soru) && await CalistirAsync(sil))
                await YenileAsync();
        }

        protected async Task FormAcAsync(KayitFormu form)
        {
            using (form)
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                    await YenileAsync();
            }
        }

        public virtual void DisaAktar(string dosyaYolu)
        {
            Tablo.ExportToXlsx(dosyaYolu);
        }

        public virtual void PdfAktar(string dosyaYolu)
        {
            PdfYazici.TabloKaydet(Tablo, Baslik, dosyaYolu);
        }

        #region Ekran kurma yardımcıları

        private static void TabloyuAyarla(GridView gorunum)
        {
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.FocusRectStyle = DrawFocusRectStyle.None;
        }

        protected GridColumn Sutun(string alan, string baslik, int genislik = 100, string? bicim = null)
        {
            return SutunEkle(Gorunum, alan, baslik, genislik, bicim);
        }

        protected static GridColumn SutunEkle(GridView gorunum, string alan, string baslik, int genislik = 100, string? bicim = null)
        {
            GridColumn sutun = gorunum.Columns.AddVisible(alan, baslik);
            sutun.Width = Kutular.Px(genislik);
            if (bicim != null)
            {
                sutun.DisplayFormat.FormatType = FormatType.Custom;
                sutun.DisplayFormat.FormatString = bicim;
            }
            return sutun;
        }

        protected static void Toplam(GridColumn sutun, SummaryItemType tur, string bicim)
        {
            sutun.Summary.Add(tur, sutun.FieldName, bicim);
        }

        protected SimpleButton Dugme(string yazi, string simge, Func<Task> tiklama)
        {
            SimpleButton dugme = new SimpleButton { Text = yazi, AutoSize = true, Margin = new Padding(Kutular.Px(4)) };
            dugme.MinimumSize = new Size(Kutular.Px(100), Kutular.Px(28));
            Ikonlar.Ata(dugme, simge);
            dugme.Click += async (s, e) =>
            {
                dugme.Enabled = false; // çift tıklamada işlem iki kez yapılmasın
                try
                {
                    await tiklama();
                }
                finally
                {
                    dugme.Enabled = true;
                }
            };
            UstPanel.Controls.Add(dugme);
            return dugme;
        }

        protected LabelControl UstYazi(string yazi, Control? kap = null)
        {
            LabelControl etiket = new LabelControl { Text = yazi };
            etiket.Margin = new Padding(Kutular.Px(8), Kutular.Px(10), Kutular.Px(2), 0);
            (kap ?? UstPanel).Controls.Add(etiket);
            return etiket;
        }

        protected T UsteEkle<T>(string yazi, T kutu, int genislik) where T : Control
        {
            // Yazı ile kutusu aynı kapta durur; satır dolunca birbirinden ayrılmadan alta geçer
            FlowLayoutPanel kap = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = Padding.Empty };
            UstYazi(yazi, kap);
            kutu.Width = Kutular.Px(genislik);
            kutu.Margin = new Padding(Kutular.Px(4), Kutular.Px(4), Kutular.Px(4), 0);
            kap.Controls.Add(kutu);
            UstPanel.Controls.Add(kap);
            return kutu;
        }

        // Tablonun altına veya sağına, boyutu fareyle ayarlanabilen ikinci bir bölüm ekler
        protected void BolumEkle(Control icerik, DockStyle yer, int boyut)
        {
            icerik.Dock = yer;
            if (yer == DockStyle.Bottom)
            {
                altBolum = icerik;
                altBolumBoyu = Kutular.Px(boyut);
            }
            icerik.Size = new Size(Kutular.Px(boyut), Kutular.Px(boyut));
            SplitterControl ayirac = new SplitterControl { Dock = yer };
            Controls.Add(ayirac);
            Controls.Add(icerik);
            // En arkadaki kontrol önce yerleşir: üst panel, sonra bölüm, sonra ayıraç, kalan yere tablo
            ayirac.SendToBack();
            icerik.SendToBack();
            UstPanel.SendToBack();
        }

        // Alt bölümde gösterilen küçük, salt okunur tablo
        protected static (GridControl Tablo, GridView Gorunum) KucukTablo(string baslik)
        {
            GridControl tablo = new GridControl();
            GridView gorunum = new GridView(tablo);
            tablo.MainView = gorunum;
            TabloyuAyarla(gorunum);
            gorunum.OptionsView.ShowViewCaption = true;
            gorunum.ViewCaption = baslik;
            return (tablo, gorunum);
        }

        #endregion
    }
}
