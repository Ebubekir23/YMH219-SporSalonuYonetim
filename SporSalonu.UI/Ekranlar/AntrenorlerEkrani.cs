using System.Collections;
using DevExpress.Data;
using DevExpress.XtraEditors;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class AntrenorlerEkrani : ListeEkrani
    {
        public AntrenorlerEkrani()
        {
            UstPanel.Visible = false;
            Toplam(Sutun("AdSoyad", "Ad soyad", 160), SummaryItemType.Count, "{0} antrenör");
            Sutun("Uzmanlik", "Uzmanlık", 200);
            Sutun("Telefon", "Telefon", 110);
            Sutun("Eposta", "E-posta", 160);
            Sutun("IseBaslamaTarihi", "İşe başlama", 100);
            Sutun("Aktif", "Aktif", 60);
        }

        public override string Baslik => "Antrenörler";
        public override bool YeniDestekleniyor => true;
        public override bool DuzenlemeDestekleniyor => true;
        public override bool SilmeDestekleniyor => true;

        private Antrenor? Secili => Gorunum.GetFocusedRow() as Antrenor;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            return (await oturum.Antrenorler.TumunuGetirAsync()).OrderBy(a => a.Ad).ThenBy(a => a.Soyad).ToList();
        }

        public override Task YeniAsync()
        {
            return FormAcAsync(new AntrenorForm(null));
        }

        public override async Task DuzenleAsync()
        {
            if (Secili != null)
                await FormAcAsync(new AntrenorForm(Secili));
        }

        public override async Task SilAsync()
        {
            Antrenor? antrenor = Secili;
            if (antrenor != null)
                await SilVeYenileAsync($"{antrenor.AdSoyad} silinsin mi?\nBu işlem geri alınamaz.", o => o.Antrenorler.SilAsync(antrenor.Id));
        }
    }

    public class AntrenorForm : KayitFormu
    {
        private readonly Antrenor? duzenlenen;
        private readonly TextEdit txtAd;
        private readonly TextEdit txtSoyad;
        private readonly TextEdit txtUzmanlik;
        private readonly TextEdit txtTelefon;
        private readonly TextEdit txtEposta;
        private readonly DateEdit dtBaslama;

        public AntrenorForm(Antrenor? antrenor) : base(antrenor == null ? "Yeni antrenör" : "Antrenör düzenle - " + antrenor.AdSoyad)
        {
            duzenlenen = antrenor;
            txtAd = Alan("Ad", Kutular.Metin(50));
            txtSoyad = Alan("Soyad", Kutular.Metin(50));
            txtUzmanlik = Alan("Uzmanlık", Kutular.Metin(100));
            txtTelefon = Alan("Telefon", Kutular.Metin(20));
            txtEposta = Alan("E-posta", Kutular.Metin(100), zorunlu: false);
            dtBaslama = Alan("İşe başlama tarihi", Kutular.Tarih(antrenor?.IseBaslamaTarihi ?? DateOnly.FromDateTime(DateTime.Today)));

            if (antrenor != null)
            {
                txtAd.Text = antrenor.Ad;
                txtSoyad.Text = antrenor.Soyad;
                txtUzmanlik.Text = antrenor.Uzmanlik;
                txtTelefon.Text = antrenor.Telefon;
                txtEposta.Text = antrenor.Eposta;
            }
        }

        protected override async Task KaydetAsync(Oturum oturum)
        {
            Antrenor antrenor = new Antrenor
            {
                Id = duzenlenen?.Id ?? 0,
                Ad = txtAd.Text,
                Soyad = txtSoyad.Text,
                Uzmanlik = txtUzmanlik.Text,
                Telefon = txtTelefon.Text,
                Eposta = txtEposta.Text,
                IseBaslamaTarihi = DateOnly.FromDateTime(dtBaslama.DateTime),
                Aktif = duzenlenen?.Aktif ?? true
            };
            if (duzenlenen == null)
            {
                await oturum.Antrenorler.EkleAsync(antrenor);
                return;
            }
            antrenor.OlusturmaTarihi = duzenlenen.OlusturmaTarihi;
            await oturum.Antrenorler.GuncelleAsync(antrenor);
        }
    }
}
