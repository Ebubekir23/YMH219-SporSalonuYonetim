using System.Collections;
using DevExpress.Data;
using DevExpress.XtraEditors;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class PaketlerEkrani : ListeEkrani
    {
        public PaketlerEkrani()
        {
            UstPanel.Visible = false;
            Toplam(Sutun("Ad", "Paket", 150), SummaryItemType.Count, "{0} paket");
            Sutun("SureGun", "Süre (gün)", 80);
            Sutun("Fiyat", "Fiyat", 100, "{0:N2} ₺");
            Sutun("Aciklama", "Açıklama", 300);
            Sutun("Aktif", "Satışta", 70);
            Gorunum.RowStyle += (s, e) =>
            {
                if (Gorunum.GetRow(e.RowHandle) is UyelikPaketi { Aktif: false })
                    e.Appearance.ForeColor = Color.Gray;
            };
        }

        public override string Baslik => "Üyelik paketleri";
        public override bool YeniDestekleniyor => true;
        public override bool DuzenlemeDestekleniyor => true;
        public override bool SilmeDestekleniyor => true;

        private UyelikPaketi? Secili => Gorunum.GetFocusedRow() as UyelikPaketi;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            return await oturum.Paketler.TumunuGetirAsync();
        }

        public override Task YeniAsync()
        {
            return FormAcAsync(new PaketForm(null));
        }

        public override async Task DuzenleAsync()
        {
            if (Secili != null)
                await FormAcAsync(new PaketForm(Secili));
        }

        public override async Task SilAsync()
        {
            UyelikPaketi? paket = Secili;
            if (paket != null)
                await SilVeYenileAsync($"\"{paket.Ad}\" paketi silinsin mi?\nBu işlem geri alınamaz.", o => o.Paketler.SilAsync(paket.Id));
        }
    }

    public class PaketForm : KayitFormu
    {
        private readonly UyelikPaketi? duzenlenen;
        private readonly TextEdit txtAd;
        private readonly SpinEdit spnSure;
        private readonly SpinEdit spnFiyat;
        private readonly TextEdit txtAciklama;
        private readonly CheckEdit chkAktif;

        public PaketForm(UyelikPaketi? paket) : base(paket == null ? "Yeni paket" : "Paket düzenle - " + paket.Ad)
        {
            duzenlenen = paket;
            txtAd = Alan("Paket adı", Kutular.Metin(50));
            txtAd.Text = paket?.Ad ?? "";
            spnSure = Alan("Süre (gün)", Kutular.Sayi(0, 9999, paket?.SureGun ?? 30));
            spnFiyat = Alan("Fiyat", Kutular.Sayi(0, 1000000, paket?.Fiyat ?? 0, ondalik: 2));
            txtAciklama = Alan("Açıklama", Kutular.Metin(200), zorunlu: false);
            txtAciklama.Text = paket?.Aciklama ?? "";
            chkAktif = Alan("Satışta", new CheckEdit { Text = "Yeni üyelere satılabilir", Checked = paket?.Aktif ?? true }, zorunlu: false);
            if (paket != null)
                Bilgi("Fiyat değişikliği yalnızca bundan sonraki satışlarda geçerli olur; satılmış üyeliklerin fiyatı değişmez.");
        }

        protected override async Task KaydetAsync(Oturum oturum)
        {
            UyelikPaketi paket = new UyelikPaketi
            {
                Id = duzenlenen?.Id ?? 0,
                Ad = txtAd.Text,
                SureGun = (int)spnSure.Value,
                Fiyat = spnFiyat.Value,
                Aciklama = txtAciklama.Text,
                Aktif = chkAktif.Checked
            };
            if (duzenlenen == null)
            {
                await oturum.Paketler.EkleAsync(paket);
                return;
            }
            paket.OlusturmaTarihi = duzenlenen.OlusturmaTarihi;
            await oturum.Paketler.GuncelleAsync(paket);
        }
    }
}
