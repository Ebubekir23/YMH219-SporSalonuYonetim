using System.Globalization;
using DevExpress.XtraEditors;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            // Tarih, para ve sayı biçimleri Türkçe olsun (17.12.2026, 1.200,00 ₺)
            CultureInfo turkce = new CultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = turkce;
            CultureInfo.DefaultThreadCurrentUICulture = turkce;
            Thread.CurrentThread.CurrentCulture = turkce;
            Thread.CurrentThread.CurrentUICulture = turkce;

            ApplicationConfiguration.Initialize();
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.75F);
            Tema.Uygula(false);
            DevExpress.XtraEditors.Controls.Localizer.Active = new TurkceDuzenleyiciMetinleri();
            DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkceTabloMetinleri();

            // Yakalanmamış bir hata olursa program kapanmasın, kullanıcıya anlaşılır mesaj gösterilsin
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Mesaj.Hata(null, e.Exception);

            Application.Run(new AnaForm());
        }
    }
}
