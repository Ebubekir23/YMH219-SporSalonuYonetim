using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    // Üye listesi: arama, gruplama, sıralama GridControl'ün kendi özellikleriyle yapılır.
    // Yeni / Düzenle / Sil komutları ana formdaki Ribbon'dan IKayitEkrani arayüzü üzerinden gelir.
    public partial class UyelerEkrani : XtraForm, IKayitEkrani
    {
        private List<Uye> uyeler = new List<Uye>();

        public event EventHandler? DurumDegisti;

        public UyelerEkrani()
        {
            InitializeComponent();
        }

        public string Baslik => "Üyeler";
        public bool YeniDestekleniyor => true;
        public bool SecimVar => SeciliUye != null;
        public bool DuzenlemeDestekleniyor => true;
        public bool SilmeDestekleniyor => true;

        private Uye? SeciliUye
        {
            get { return gorunum.GetFocusedRow() as Uye; }
        }

        private async void UyelerEkrani_Load(object? sender, EventArgs e)
        {
            await YenileAsync();
        }

        public async Task YenileAsync()
        {
            int? seciliId = SeciliUye?.Id;
            try
            {
                UseWaitCursor = true;
                using Oturum oturum = new Oturum();
                uyeler = await oturum.Uyeler.TumunuGetirAsync();
                grid.DataSource = uyeler.OrderBy(u => u.Ad).ThenBy(u => u.Soyad).ToList();
                if (seciliId.HasValue)
                    SatiriSec(seciliId.Value);
            }
            catch (Exception hata)
            {
                Mesaj.Hata(this, hata);
            }
            finally
            {
                UseWaitCursor = false;
                DurumDegisti?.Invoke(this, EventArgs.Empty);
            }
        }

        public async Task YeniAsync()
        {
            using UyeDuzenleForm form = new UyeDuzenleForm(null);
            if (form.ShowDialog(this) == DialogResult.OK)
            {
                await YenileAsync();
                SatiriSec(form.KaydedilenId);
            }
        }

        public async Task DuzenleAsync()
        {
            Uye? uye = SeciliUye;
            if (uye == null)
                return;

            using UyeDuzenleForm form = new UyeDuzenleForm(uye);
            if (form.ShowDialog(this) == DialogResult.OK)
                await YenileAsync();
        }

        public async Task SilAsync()
        {
            Uye? uye = SeciliUye;
            if (uye == null || !Mesaj.Onay(this, $"{uye.AdSoyad} silinsin mi?\nBu işlem geri alınamaz."))
                return;

            try
            {
                using Oturum oturum = new Oturum();
                await oturum.Uyeler.SilAsync(uye.Id);
                await YenileAsync();
            }
            catch (Exception hata)
            {
                Mesaj.Hata(this, hata);
            }
        }

        public void DisaAktar(string dosyaYolu)
        {
            grid.ExportToXlsx(dosyaYolu);
        }

        public void PdfAktar(string dosyaYolu)
        {
            PdfYazici.TabloKaydet(grid, "Üye Listesi", dosyaYolu);
        }

        private void SatiriSec(int id)
        {
            int satir = gorunum.LocateByValue("Id", id);
            if (satir != GridControl.InvalidRowHandle)
                gorunum.FocusedRowHandle = satir;
        }

        // Yaş veritabanında tutulmaz, doğum tarihinden hesaplanıp gösterilir
        private void gorunum_CustomUnboundColumnData(object? sender, CustomColumnDataEventArgs e)
        {
            if (e.Column == colYas && e.IsGetData && e.Row is Uye uye)
                e.Value = uye.Yas(DateOnly.FromDateTime(DateTime.Today));
        }

        // Enum değerleri ekranda Türkçe karakterlerle görünsün (Kadin -> Kadın)
        private void gorunum_CustomColumnDisplayText(object? sender, DevExpress.XtraGrid.Views.Base.CustomColumnDisplayTextEventArgs e)
        {
            if (e.Column.FieldName == nameof(Uye.Cinsiyet) && e.Value is Cinsiyet cinsiyet)
                e.DisplayText = Metinler.Cinsiyet(cinsiyet);
        }

        // Pasif üyeler soluk görünür
        private void gorunum_RowStyle(object? sender, RowStyleEventArgs e)
        {
            if (gorunum.GetRow(e.RowHandle) is Uye { Aktif: false })
                e.Appearance.ForeColor = Color.Gray;
        }

        private void gorunum_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
        {
            DurumDegisti?.Invoke(this, EventArgs.Empty);
        }

        private async void gorunum_DoubleClick(object? sender, EventArgs e)
        {
            GridHitInfo bilgi = gorunum.CalcHitInfo(grid.PointToClient(MousePosition));
            if (bilgi.InRow)
                await DuzenleAsync();
        }
    }
}
