using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.Images;
using DevExpress.XtraBars;

namespace SporSalonu.UI.Altyapi
{
    // DevExpress'in hazır SVG simge kütüphanesinden (Image Gallery) simge atar
    public static class Ikonlar
    {
        public static void Ata(BarItem dugme, string simge)
        {
            dugme.ImageOptions.SvgImage = Getir(simge);
        }

        public static void Ata(SimpleButton dugme, string simge)
        {
            dugme.ImageOptions.SvgImage = Getir(simge);
            dugme.ImageOptions.SvgImageSize = new Size(Kutular.Px(18), Kutular.Px(18));
        }

        // Simge bulunamazsa null döner; düğme yalnızca yazısıyla görünür
        private static SvgImage? Getir(string simge)
        {
            try
            {
                return ImageResourceCache.Default.GetSvgImage("svgimages/" + simge.Replace(" ", "%20"));
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
