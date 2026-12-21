using System.Collections;
using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SporSalonu.Core.Istisnalar;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    // Tablodaki satır: üyelik + üye + paket + ödeme toplamı
    public class UyelikSatiri
    {
        public UyelikSatiri(Uyelik uyelik, DateOnly bugun)
        {
            Uyelik = uyelik;
            Durum = uyelik.AktifMi(bugun) ? "Devam ediyor" : bugun < uyelik.BaslangicTarihi ? "Başlamadı" : "Bitti";
        }

        public Uyelik Uyelik { get; }
        public string AdSoyad => Uyelik.Uye.AdSoyad;
        public string Telefon => Uyelik.Uye.Telefon;
        public string Paket => Uyelik.Paket.Ad;
        public DateOnly Baslangic => Uyelik.BaslangicTarihi;
        public DateOnly Bitis => Uyelik.BitisTarihi;
        public decimal Fiyat => Uyelik.Fiyat;
        public decimal Odenen => Uyelik.OdenenTutar;
        public decimal KalanBorc => Uyelik.KalanBorc;
        public string Durum { get; }
    }

    // Paket satışı ve ödeme alma. Altta seçili üyeliğin ödemeleri görünür.
    public class UyeliklerEkrani : ListeEkrani
    {
        private const string Para = "{0:N2} ₺";
        private readonly ImageComboBoxEdit cmbSuzgec;
        private readonly GridControl odemeTablosu;

        public UyeliklerEkrani()
        {
            Dugme("Paket sat", "outlook inspired/neworder.svg", YeniAsync);
            Dugme("Ödeme al", "icon builder/business_money.svg", DuzenleAsync);
            cmbSuzgec = UsteEkle("Göster:", Kutular.Secenek(new[]
            {
                ("Tüm üyelikler", "tum"), ("Devam edenler", "aktif"), ("Borcu olanlar", "borclu"), ("Süresi bitenler", "biten")
            }, "tum"), 180);
            cmbSuzgec.EditValueChanged += async (s, e) => await YenileAsync();

            Toplam(Sutun("AdSoyad", "Üye", 160), SummaryItemType.Count, "{0} üyelik");
            Sutun("Telefon", "Telefon", 110);
            Sutun("Paket", "Paket", 110);
            Sutun("Baslangic", "Başlangıç", 90);
            Sutun("Bitis", "Bitiş", 90);
            Toplam(Sutun("Fiyat", "Fiyat", 100, Para), SummaryItemType.Sum, Para);
            Toplam(Sutun("Odenen", "Ödenen", 100, Para), SummaryItemType.Sum, Para);
            Toplam(Sutun("KalanBorc", "Kalan borç", 100, Para), SummaryItemType.Sum, Para);
            Sutun("Durum", "Durum", 100);
            Gorunum.RowCellStyle += (s, e) =>
            {
                if (e.Column.FieldName == "KalanBorc" && e.CellValue is decimal borc && borc > 0)
                    e.Appearance.ForeColor = Color.Firebrick;
            };

            (odemeTablosu, GridView odemeler) = KucukTablo("Seçili üyeliğin ödemeleri");
            SutunEkle(odemeler, "Tarih", "Tarih", 130, "{0:dd.MM.yyyy HH:mm}");
            SutunEkle(odemeler, "Tutar", "Tutar", 100, Para);
            SutunEkle(odemeler, "Yontem", "Ödeme yöntemi", 120);
            SutunEkle(odemeler, "Aciklama", "Açıklama", 250);
            odemeler.CustomColumnDisplayText += (s, e) =>
            {
                if (e.Value is OdemeYontemi yontem)
                    e.DisplayText = Metinler.OdemeYontemi(yontem);
            };
            BolumEkle(odemeTablosu, DockStyle.Bottom, 160);
        }

        public override string Baslik => "Üyelik ve ödeme";
        public override bool YeniDestekleniyor => true;

        private UyelikSatiri? Secili => Gorunum.GetFocusedRow() as UyelikSatiri;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            DateOnly bugun = DateOnly.FromDateTime(DateTime.Today);
            IEnumerable<UyelikSatiri> satirlar = (await oturum.Uyelikler.TumunuGetirAsync()).Select(u => new UyelikSatiri(u, bugun));
            satirlar = cmbSuzgec.EditValue switch
            {
                "aktif" => satirlar.Where(s => s.Uyelik.AktifMi(bugun)),
                "borclu" => satirlar.Where(s => s.KalanBorc > 0),
                "biten" => satirlar.Where(s => s.Bitis < bugun),
                _ => satirlar
            };
            return satirlar.ToList();
        }

        protected override void SecimDegisti()
        {
            odemeTablosu.DataSource = Secili?.Uyelik.Odemeler.OrderBy(o => o.Tarih).ToList();
        }

        public override async Task YeniAsync()
        {
            List<Uye> uyeler = new List<Uye>();
            List<UyelikPaketi> paketler = new List<UyelikPaketi>();
            bool tamam = await CalistirAsync(async oturum =>
            {
                uyeler = (await oturum.Uyeler.TumunuGetirAsync()).Where(u => u.Aktif).ToList();
                paketler = (await oturum.Uyelikler.AktifPaketlerAsync()).OrderBy(p => p.Id).ToList();
            });
            if (tamam)
                await FormAcAsync(new PaketSatForm(uyeler, paketler));
        }

        // Bu ekranda çift tıklama ödeme alır; satılan paket ve fiyat sonradan değiştirilmez
        public override async Task DuzenleAsync()
        {
            UyelikSatiri? satir = Secili;
            if (satir == null)
                Mesaj.Uyari(this, "Önce tablodan bir üyelik seçin.");
            else if (satir.KalanBorc == 0)
                Mesaj.Bilgi(this, $"{satir.AdSoyad} bu üyeliğin ödemesini tamamlamış.");
            else
                await FormAcAsync(new OdemeAlForm(satir));
        }
    }

    public class PaketSatForm : KayitFormu
    {
        private readonly List<UyelikPaketi> paketler;
        private readonly SearchLookUpEdit cmbUye;
        private readonly ImageComboBoxEdit cmbPaket;
        private readonly DateEdit dtBaslangic;
        private readonly SpinEdit spnOdeme;
        private readonly ImageComboBoxEdit cmbYontem;

        public PaketSatForm(List<Uye> uyeler, List<UyelikPaketi> paketler) : base("Paket sat")
        {
            this.paketler = paketler;
            cmbUye = Alan("Üye", Kutular.UyeSecici(uyeler));
            cmbPaket = Alan("Paket", Kutular.Secenek(paketler.Select(p => ($"{p.Ad} - {p.SureGun} gün - {p.Fiyat:N0} ₺", p.Id)), 0));
            dtBaslangic = Alan("Başlangıç tarihi", Kutular.Tarih(DateOnly.FromDateTime(DateTime.Today)));
            spnOdeme = Alan("Alınan ödeme", Kutular.Sayi(0, 1000000, 0, ondalik: 2), zorunlu: false);
            cmbYontem = Alan("Ödeme yöntemi", Kutular.OdemeYontemi(), zorunlu: false);
            Bilgi("Üyenin süren bir üyeliği varsa yeni paket onun bitişinden sonra başlar. Ödeme 0 bırakılırsa tutarın tamamı borç yazılır.");

            // Paket seçilince ödeme kutusuna paketin fiyatı gelir
            cmbPaket.EditValueChanged += (s, e) => spnOdeme.Value = SeciliPaket?.Fiyat ?? 0;
        }

        private UyelikPaketi? SeciliPaket => paketler.FirstOrDefault(p => p.Id == Kutular.SeciliId(cmbPaket));

        protected override async Task KaydetAsync(Oturum oturum)
        {
            int uyeId = ZorunluSecim(cmbUye, "Üye");
            int paketId = ZorunluSecim(cmbPaket, "Paket");
            // Satıştan önce bakılır; yoksa üyelik kaydedilip ödeme reddedilirdi
            if (spnOdeme.Value > SeciliPaket!.Fiyat)
                throw new DogrulamaHatasi("Alınan ödeme", $"Ödeme paket fiyatından fazla olamaz ({SeciliPaket.Fiyat:N2} ₺).");

            Uyelik uyelik = await oturum.Uyelikler.SatAsync(uyeId, paketId, DateOnly.FromDateTime(dtBaslangic.DateTime));
            if (spnOdeme.Value > 0)
                await oturum.Uyelikler.OdemeAlAsync(uyelik.Id, spnOdeme.Value, (OdemeYontemi)cmbYontem.EditValue);
        }
    }

    public class OdemeAlForm : KayitFormu
    {
        private readonly int uyelikId;
        private readonly SpinEdit spnTutar;
        private readonly ImageComboBoxEdit cmbYontem;
        private readonly TextEdit txtAciklama;

        public OdemeAlForm(UyelikSatiri satir) : base("Ödeme al - " + satir.AdSoyad)
        {
            uyelikId = satir.Uyelik.Id;
            Bilgi($"{satir.Paket} paketi, fiyat {satir.Fiyat:N2} ₺, kalan borç {satir.KalanBorc:N2} ₺");
            spnTutar = Alan("Tutar", Kutular.Sayi(0, 1000000, satir.KalanBorc, ondalik: 2));
            cmbYontem = Alan("Ödeme yöntemi", Kutular.OdemeYontemi());
            txtAciklama = Alan("Açıklama", Kutular.Metin(200), zorunlu: false);
        }

        protected override Task KaydetAsync(Oturum oturum)
        {
            return oturum.Uyelikler.OdemeAlAsync(uyelikId, spnTutar.Value, (OdemeYontemi)cmbYontem.EditValue, txtAciklama.Text);
        }
    }
}
