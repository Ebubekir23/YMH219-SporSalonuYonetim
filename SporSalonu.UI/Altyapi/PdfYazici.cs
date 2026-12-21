using DevExpress.XtraGrid;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrintingLinks;

namespace SporSalonu.UI.Altyapi
{
    // Ekrandaki tabloyu veya metni başlıklı, sayfa numaralı A4 PDF dosyasına yazar (DevExpress XtraPrinting)
    public static class PdfYazici
    {
        private const string Program = "Spor Salonu Yönetim Sistemi";

        public static void TabloKaydet(GridControl tablo, string baslik, string dosyaYolu)
        {
            using PrintingSystem sistem = new PrintingSystem();
            using PrintableComponentLink baglanti = new PrintableComponentLink(sistem) { Component = tablo, Landscape = true };
            Kaydet(baglanti, baslik, dosyaYolu);
        }

        public static void MetinKaydet(string baslik, string metin, string dosyaYolu)
        {
            using PrintingSystem sistem = new PrintingSystem();
            using Link baglanti = new Link(sistem);
            baglanti.CreateDetailArea += (s, e) =>
            {
                // Satırlar ayrı ayrı çizilir; böylece sayfa sonuna gelen satır ortadan bölünmez
                e.Graph.Font = new Font("Segoe UI", 10.5F);
                e.Graph.BackColor = Color.Transparent;
                float genislik = e.Graph.ClientPageSize.Width;
                float y = 0;
                foreach (string satir in metin.Replace("\r", "").Split('\n'))
                {
                    string yazi = satir.Length == 0 ? " " : satir;
                    float yukseklik = e.Graph.MeasureString(yazi, (int)genislik).Height + 3;
                    e.Graph.DrawString(yazi, Color.Black, new RectangleF(0, y, genislik, yukseklik), BorderSide.None);
                    y += yukseklik;
                }
            };
            Kaydet(baglanti, baslik, dosyaYolu);
        }

        private static void Kaydet(LinkBase baglanti, string baslik, string dosyaYolu)
        {
            baglanti.PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            baglanti.Margins = new System.Drawing.Printing.Margins(50, 50, 80, 60);

            PageHeaderArea ust = new PageHeaderArea(
                new[] { Program, baslik, DateTime.Now.ToString("dd.MM.yyyy HH:mm") }, new Font("Segoe UI", 10F, FontStyle.Bold), BrickAlignment.Center);
            PageFooterArea alt = new PageFooterArea(
                new[] { "", "", "Sayfa [Page # of Pages #]" }, new Font("Segoe UI", 8F), BrickAlignment.Center);
            baglanti.PageHeaderFooter = new PageHeaderFooter(ust, alt);

            baglanti.CreateDocument();
            baglanti.PrintingSystemBase.ExportToPdf(dosyaYolu);
        }
    }
}
