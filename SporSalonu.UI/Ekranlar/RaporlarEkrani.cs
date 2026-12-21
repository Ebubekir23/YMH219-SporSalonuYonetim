using System.Collections;
using DevExpress.Data;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    // Seçilen rapor tabloda, varsa grafiği altında görünür. Ribbon'dan Excel veya PDF olarak alınır.
    public class RaporlarEkrani : ListeEkrani
    {
        private readonly ImageComboBoxEdit cmbRapor;
        private readonly ChartControl grafik = new ChartControl();
        private RaporTanimi? kuruluRapor;

        public RaporlarEkrani()
        {
            int yil = DateTime.Today.Year;
            RaporTanimi[] raporlar =
            {
                new AylikGelirRaporu(yil), new AylikGelirRaporu(yil - 1), new BorcluUyelerRaporu(), new BitecekUyeliklerRaporu(),
                new BitenUyeliklerRaporu(), new DersDolulukRaporu(), new SaatlikYogunlukRaporu()
            };
            cmbRapor = UsteEkle("Rapor:", Kutular.Secenek(raporlar.Select(r => (r.Ad, r)), raporlar[0]), 300);
            cmbRapor.EditValueChanged += async (s, e) => await YenileAsync();
            Gorunum.OptionsFind.AlwaysVisible = false; // raporlar kısa; yer grafiğe kalsın
            BolumEkle(grafik, DockStyle.Bottom, 220);
        }

        public override string Baslik => "Raporlar";

        private RaporTanimi SeciliRapor => (RaporTanimi)cmbRapor.EditValue;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            RaporTanimi rapor = SeciliRapor;
            IList veri = await rapor.GetirAsync(oturum);
            if (rapor != kuruluRapor)
                SutunlariKur(rapor);
            GrafigiCiz(rapor, veri);
            return veri;
        }

        private void SutunlariKur(RaporTanimi rapor)
        {
            Tablo.DataSource = null;
            Gorunum.BeginUpdate(); // sütunlar tek tek değil, hepsi eklendikten sonra yerleşsin
            Gorunum.Columns.Clear();
            foreach (SutunTanimi tanim in rapor.Sutunlar)
            {
                GridColumn sutun = Sutun(tanim.Alan, tanim.Baslik, tanim.Genislik, tanim.Bicim);
                if (tanim.Toplam)
                    Toplam(sutun, SummaryItemType.Sum, tanim.Bicim ?? "{0}");
            }
            Gorunum.EndUpdate();
            kuruluRapor = rapor;
        }

        private void GrafigiCiz(RaporTanimi rapor, IList veri)
        {
            grafik.Series.Clear();
            GrafikTanimi? tanim = rapor.Grafik;
            grafik.Visible = tanim != null;
            if (tanim == null)
                return;

            Series seri = new Series(tanim.Baslik, ViewType.Bar) { DataSource = veri, ArgumentDataMember = tanim.Arguman };
            seri.ValueDataMembers.AddRange(new[] { tanim.Deger });
            seri.ArgumentScaleType = ScaleType.Qualitative;
            grafik.Series.Add(seri);
            grafik.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
            grafik.Titles.Clear();
            grafik.Titles.Add(new ChartTitle { Text = tanim.Baslik, DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 11F) });
            if (grafik.Diagram is XYDiagram diyagram)
                diyagram.AxisY.Label.TextPattern = "{V:N0}";
        }

        public override void PdfAktar(string dosyaYolu)
        {
            PdfYazici.TabloKaydet(Tablo, SeciliRapor.Ad, dosyaYolu);
        }
    }
}
