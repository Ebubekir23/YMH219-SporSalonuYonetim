using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Mask;
using SporSalonu.Core.Varliklar;

namespace SporSalonu.UI.Altyapi
{
    // Kodla kurulan ekranlarda tekrar tekrar kullanılan DevExpress kutularını hazırlar
    public static class Kutular
    {
        private static readonly float olcek = EkranOlcegi();

        // Ekran ölçeği (%125, %150) dikkate alınmış piksel değeri
        public static int Px(int deger)
        {
            return (int)Math.Round(deger * olcek);
        }

        private static float EkranOlcegi()
        {
            using Graphics g = Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96f;
        }

        public static TextEdit Metin(int maksimum)
        {
            TextEdit kutu = new TextEdit();
            kutu.Properties.MaxLength = maksimum;
            return kutu;
        }

        public static SpinEdit Sayi(decimal enAz, decimal enCok, decimal deger, int ondalik = 0)
        {
            SpinEdit kutu = new SpinEdit();
            kutu.Properties.MinValue = enAz;
            kutu.Properties.MaxValue = enCok;
            kutu.Properties.IsFloatValue = ondalik > 0;
            kutu.Properties.Mask.EditMask = "n" + ondalik;
            kutu.Properties.Mask.UseMaskAsDisplayFormat = true;
            kutu.Value = deger;
            return kutu;
        }

        // Boş bırakılabilen sayı kutusu (ör. yağ oranı ölçülmemiş olabilir)
        public static TextEdit IstegeBagliSayi()
        {
            TextEdit kutu = new TextEdit();
            kutu.Properties.Mask.MaskType = MaskType.Numeric;
            kutu.Properties.Mask.EditMask = "n1";
            kutu.Properties.Mask.UseMaskAsDisplayFormat = true;
            kutu.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
            kutu.Properties.NullValuePrompt = "İsteğe bağlı";
            kutu.EditValue = null;
            return kutu;
        }

        public static DateEdit Tarih(DateOnly deger)
        {
            DateEdit kutu = new DateEdit();
            kutu.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
            kutu.DateTime = deger.ToDateTime(TimeOnly.MinValue);
            return kutu;
        }

        // Sabit seçeneklerden biri (enum, paket, rapor...)
        public static ImageComboBoxEdit Secenek<T>(IEnumerable<(string Yazi, T Deger)> secenekler, T secili)
        {
            ImageComboBoxEdit kutu = new ImageComboBoxEdit();
            foreach (var (yazi, deger) in secenekler)
                kutu.Properties.Items.Add(new ImageComboBoxItem(yazi, deger));
            kutu.EditValue = secili;
            return kutu;
        }

        public static ImageComboBoxEdit OdemeYontemi()
        {
            return Secenek(Enum.GetValues<OdemeYontemi>().Select(y => (Metinler.OdemeYontemi(y), y)), Core.Varliklar.OdemeYontemi.Nakit);
        }

        // Ad, soyad veya telefonla aranabilen üye seçim kutusu
        public static SearchLookUpEdit UyeSecici(IEnumerable<Uye> uyeler)
        {
            SearchLookUpEdit kutu = new SearchLookUpEdit();
            kutu.Properties.DisplayMember = "AdSoyad";
            kutu.Properties.ValueMember = "Id";
            kutu.Properties.NullText = "Üye seçin...";
            kutu.Properties.PopupFormSize = new Size(Px(420), Px(320));
            kutu.Properties.PopupView.Columns.AddVisible("AdSoyad", "Ad soyad");
            kutu.Properties.PopupView.Columns.AddVisible("Telefon", "Telefon");
            UyeleriDoldur(kutu, uyeler);
            return kutu;
        }

        public static void UyeleriDoldur(SearchLookUpEdit kutu, IEnumerable<Uye> uyeler)
        {
            kutu.Properties.DataSource = uyeler.OrderBy(u => u.Ad).ThenBy(u => u.Soyad).ToList();
        }

        public static int? SeciliId(BaseEdit kutu)
        {
            return kutu.EditValue is int id ? id : null;
        }
    }
}
