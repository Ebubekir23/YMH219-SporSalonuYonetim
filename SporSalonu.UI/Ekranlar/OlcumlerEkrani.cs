using System.Collections;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using SporSalonu.Business.Servisler;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class OlcumSatiri
    {
        public OlcumSatiri(Olcum olcum, int? boyCm)
        {
            Olcum = olcum;
            Vki = olcum.VucutKitleIndeksi(boyCm);
        }

        public Olcum Olcum { get; }
        public DateOnly Tarih => Olcum.Tarih;
        public decimal KiloKg => Olcum.KiloKg;
        public decimal? YagOrani => Olcum.YagOrani;
        public decimal? BelCevresiCm => Olcum.BelCevresiCm;
        public decimal? Vki { get; }
        public string? VkiDurumu => OlcumServisi.VkiDurumu(Vki);
    }

    // Üyenin ölçüm geçmişi ve kilo / yağ oranı değişim grafiği
    public class OlcumlerEkrani : ListeEkrani
    {
        private readonly SearchLookUpEdit cmbUye;
        private readonly LabelControl lblOzet;
        private readonly ChartControl grafik = new ChartControl();
        private bool uyelerYuklendi;

        public OlcumlerEkrani()
        {
            cmbUye = UsteEkle("Üye:", Kutular.UyeSecici(new List<Uye>()), 240);
            cmbUye.EditValueChanged += async (s, e) => await YenileAsync();
            lblOzet = UstYazi("");

            Gorunum.OptionsFind.AlwaysVisible = false;
            Toplam(Sutun("Tarih", "Tarih", 90), SummaryItemType.Count, "{0} ölçüm");
            Sutun("KiloKg", "Kilo (kg)", 80, "{0:N1}");
            Sutun("YagOrani", "Yağ oranı (%)", 90, "{0:N1}");
            Sutun("BelCevresiCm", "Bel (cm)", 80, "{0:N1}");
            Sutun("Vki", "VKİ", 60, "{0:N1}");
            Sutun("VkiDurumu", "VKİ durumu", 100);

            grafik.Titles.Add(new ChartTitle { Text = "Kilo ve yağ oranı değişimi", DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 12F) });
            BolumEkle(grafik, DockStyle.Right, 500);
        }

        public override string Baslik => "Ölçümler";
        public override bool YeniDestekleniyor => true;
        public override bool SilmeDestekleniyor => true;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            if (!uyelerYuklendi)
            {
                Kutular.UyeleriDoldur(cmbUye, await oturum.Uyeler.TumunuGetirAsync());
                uyelerYuklendi = true;
            }

            List<OlcumSatiri> satirlar = new List<OlcumSatiri>();
            if (Kutular.SeciliId(cmbUye) is int uyeId)
            {
                Uye uye = await oturum.Uyeler.DetayliGetirAsync(uyeId);
                satirlar = (await oturum.Olcumler.UyeninOlcumleriAsync(uyeId)).Select(o => new OlcumSatiri(o, uye.BoyCm)).ToList();
                lblOzet.Text = OzetYaz(await oturum.Olcumler.OzetAsync(uyeId));
            }
            else
            {
                lblOzet.Text = "Ölçümlerini görmek için üye seçin.";
            }
            GrafigiCiz(satirlar);
            return satirlar;
        }

        private static string OzetYaz(OlcumOzeti ozet)
        {
            if (ozet.OlcumSayisi == 0)
                return "Bu üyenin ölçümü yok. Yeni düğmesiyle ekleyebilirsiniz.";

            string yazi = $"İlk ölçümden beri kilo: {ozet.KiloDegisimi:+0.0;-0.0;0} kg";
            if (ozet.YagDegisimi.HasValue)
                yazi += $"   Yağ: {ozet.YagDegisimi:+0.0;-0.0;0} puan";
            if (ozet.GuncelVki.HasValue)
                yazi += $"   VKİ: {ozet.GuncelVki:N1} ({ozet.VkiDurumu})";
            return yazi;
        }

        private void GrafigiCiz(List<OlcumSatiri> satirlar)
        {
            grafik.Series.Clear();
            if (satirlar.Count == 0)
                return;

            Series kilo = new Series("Kilo (kg)", ViewType.Line) { ArgumentScaleType = ScaleType.DateTime };
            Series yag = new Series("Yağ oranı (%)", ViewType.Line) { ArgumentScaleType = ScaleType.DateTime };
            foreach (OlcumSatiri satir in satirlar)
            {
                DateTime tarih = satir.Tarih.ToDateTime(TimeOnly.MinValue);
                kilo.Points.Add(new SeriesPoint(tarih, (double)satir.KiloKg));
                if (satir.YagOrani.HasValue)
                    yag.Points.Add(new SeriesPoint(tarih, (double)satir.YagOrani.Value));
            }
            grafik.Series.AddRange(new[] { kilo, yag });
            foreach (Series seri in new[] { kilo, yag })
                ((LineSeriesView)seri.View).MarkerVisibility = DefaultBoolean.True;

            // Yağ oranı ayrı eksende çizilir, çünkü iki değerin ölçeği farklı
            if (grafik.Diagram is XYDiagram diyagram)
            {
                SecondaryAxisY yagEkseni = new SecondaryAxisY("Yağ");
                diyagram.SecondaryAxesY.Clear();
                diyagram.SecondaryAxesY.Add(yagEkseni);
                ((LineSeriesView)yag.View).AxisY = yagEkseni;
                diyagram.AxisY.WholeRange.AlwaysShowZeroLevel = false;
                yagEkseni.WholeRange.AlwaysShowZeroLevel = false;
                diyagram.AxisY.Title.Text = "Kilo (kg)";
                diyagram.AxisY.Title.Visibility = DefaultBoolean.True;
                yagEkseni.Title.Text = "Yağ oranı (%)";
                yagEkseni.Title.Visibility = DefaultBoolean.True;
                diyagram.AxisX.Label.TextPattern = "{A:MMM yy}";
            }
            grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            grafik.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            grafik.Legend.Direction = LegendDirection.LeftToRight;
        }

        public override async Task YeniAsync()
        {
            if (Kutular.SeciliId(cmbUye) is int uyeId)
                await FormAcAsync(new OlcumForm(uyeId, cmbUye.Text));
            else
                Mesaj.Uyari(this, "Önce ölçümü girilecek üyeyi seçin.");
        }

        public override async Task SilAsync()
        {
            if (Gorunum.GetFocusedRow() is OlcumSatiri satir)
                await SilVeYenileAsync($"{satir.Tarih:dd.MM.yyyy} tarihli ölçüm silinsin mi?", o => o.Olcumler.SilAsync(satir.Olcum.Id));
        }
    }

    public class OlcumForm : KayitFormu
    {
        private readonly int uyeId;
        private readonly DateEdit dtTarih;
        private readonly SpinEdit spnKilo;
        private readonly TextEdit txtYag;
        private readonly TextEdit txtBel;

        public OlcumForm(int uyeId, string adSoyad) : base("Yeni ölçüm - " + adSoyad)
        {
            this.uyeId = uyeId;
            dtTarih = Alan("Tarih", Kutular.Tarih(DateOnly.FromDateTime(DateTime.Today)));
            spnKilo = Alan("Kilo", Kutular.Sayi(0, 500, 70, ondalik: 1));
            txtYag = Alan("Yağ oranı", Kutular.IstegeBagliSayi(), zorunlu: false);
            txtBel = Alan("Bel çevresi", Kutular.IstegeBagliSayi(), zorunlu: false);
        }

        protected override Task KaydetAsync(Oturum oturum)
        {
            return oturum.Olcumler.EkleAsync(new Olcum
            {
                UyeId = uyeId,
                Tarih = DateOnly.FromDateTime(dtTarih.DateTime),
                KiloKg = spnKilo.Value,
                YagOrani = Oku(txtYag),
                BelCevresiCm = Oku(txtBel)
            });
        }

        private static decimal? Oku(TextEdit kutu)
        {
            return string.IsNullOrWhiteSpace(kutu.EditValue?.ToString()) ? null : Convert.ToDecimal(kutu.EditValue);
        }
    }
}
