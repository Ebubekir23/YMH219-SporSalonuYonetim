using DevExpress.LookAndFeel;

namespace SporSalonu.UI.Altyapi
{
    // Açık ve koyu tema arasında geçiş; tablolardaki uyarı renkleri de seçili temaya göre verilir
    public static class Tema
    {
        public static bool Koyu { get; private set; }

        public static Color Kirmizi
        {
            get { return Koyu ? Color.FromArgb(255, 128, 128) : Color.Firebrick; }
        }

        public static Color Yesil
        {
            get { return Koyu ? Color.FromArgb(110, 220, 150) : Color.SeaGreen; }
        }

        public static Color Soluk
        {
            get { return Koyu ? Color.DarkGray : Color.Gray; }
        }

        public static void Uygula(bool koyu)
        {
            Koyu = koyu;
            UserLookAndFeel.Default.SetSkinStyle(koyu ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
        }
    }
}
