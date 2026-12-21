using SporSalonu.Core.Varliklar;

namespace SporSalonu.UI.Altyapi
{
    // Enum değerlerinin ekranda gösterilecek Türkçe karşılıkları
    public static class Metinler
    {
        public static string Cinsiyet(Cinsiyet deger) => deger switch
        {
            Core.Varliklar.Cinsiyet.Kadin => "Kadın",
            Core.Varliklar.Cinsiyet.Erkek => "Erkek",
            _ => "Belirtilmedi"
        };

        public static string OdemeYontemi(OdemeYontemi deger) => deger switch
        {
            Core.Varliklar.OdemeYontemi.KrediKarti => "Kredi kartı",
            Core.Varliklar.OdemeYontemi.Havale => "Havale / EFT",
            _ => "Nakit"
        };

        public static string Hedef(AntrenmanHedefi deger) => deger switch
        {
            AntrenmanHedefi.KiloVerme => "Kilo verme",
            AntrenmanHedefi.KasKazanma => "Kas kazanma",
            AntrenmanHedefi.Dayaniklilik => "Dayanıklılık",
            _ => "Genel sağlık"
        };

        public static string Gun(DayOfWeek gun)
        {
            return new System.Globalization.CultureInfo("tr-TR").DateTimeFormat.GetDayName(gun);
        }
    }
}
