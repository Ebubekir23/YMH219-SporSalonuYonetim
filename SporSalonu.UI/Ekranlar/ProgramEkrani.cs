using System.Collections;
using DevExpress.XtraEditors;
using SporSalonu.Business.YapayZeka;
using SporSalonu.Core.Varliklar;
using SporSalonu.UI.Altyapi;

namespace SporSalonu.UI.Ekranlar
{
    public class ProgramSatiri
    {
        public ProgramSatiri(AntrenmanProgrami program)
        {
            Program = program;
        }

        public AntrenmanProgrami Program { get; }
        public DateTime Tarih => Program.OlusturmaTarihi;
        public string Hedef => Metinler.Hedef(Program.Hedef);
        public string Kaynak => Program.YapayZekaIleOlusturuldu ? "Yapay zekâ" : "Elle yazıldı";
    }

    // Üye ve hedef seçilir, Gemini program önerir. Öneri görevli tarafından okunup düzenlenebilir,
    // ancak "Programı kaydet" denince veritabanına yazılır. Solda üyenin eski programları görünür.
    public class ProgramEkrani : ListeEkrani
    {
        private readonly SearchLookUpEdit cmbUye;
        private readonly ImageComboBoxEdit cmbHedef;
        private readonly ImageComboBoxEdit cmbSeviye;
        private readonly SpinEdit spnGun;
        private readonly SpinEdit spnSure;
        private readonly TextEdit txtNot;
        private readonly MemoEdit memProgram = new MemoEdit();
        private bool uyelerYuklendi;
        private bool yeniOneri; // kutuda yapay zekâdan gelmiş, henüz kaydedilmemiş metin var

        public ProgramEkrani()
        {
            cmbUye = UsteEkle("Üye:", Kutular.UyeSecici(new List<Uye>()), 220);
            cmbUye.EditValueChanged += async (s, e) =>
            {
                yeniOneri = false;
                memProgram.Text = ""; // önceki üyenin metni yeni üyeye kaydedilmesin
                await YenileAsync();
            };
            cmbHedef = UsteEkle("Hedef:", Kutular.Secenek(Enum.GetValues<AntrenmanHedefi>().Select(h => (Metinler.Hedef(h), h)), AntrenmanHedefi.GenelSaglik), 130);
            cmbSeviye = UsteEkle("Seviye:", Kutular.Secenek(new[]
            {
                ("Başlangıç", DeneyimSeviyesi.Baslangic), ("Orta", DeneyimSeviyesi.Orta), ("İleri", DeneyimSeviyesi.Ileri)
            }, DeneyimSeviyesi.Baslangic), 110);
            spnGun = UsteEkle("Haftada gün:", Kutular.Sayi(1, 7, 3), 60);
            spnSure = UsteEkle("Dakika:", Kutular.Sayi(20, 180, 60), 70);
            txtNot = UsteEkle("Not:", Kutular.Metin(300), 260);
            txtNot.Properties.NullValuePrompt = "Ör. dizinde ağrı var";
            Dugme("Yapay zekâ ile oluştur", "icon builder/business_idea.svg", OlusturAsync);
            Dugme("Programı kaydet", "icon builder/actions_new.svg", KaydetAsync);

            Gorunum.OptionsFind.AlwaysVisible = false;
            Gorunum.OptionsView.ShowFooter = false;
            Sutun("Tarih", "Tarih", 120, "{0:dd.MM.yyyy HH:mm}");
            Sutun("Hedef", "Hedef", 100);
            Sutun("Kaynak", "Kaynak", 90);

            memProgram.Properties.MaxLength = AntrenmanProgramiServisi.MaksimumIcerik;
            memProgram.Properties.NullValuePrompt = "Program burada görünür. Kaydetmeden önce okuyup düzenleyebilirsiniz.";
            BolumEkle(memProgram, DockStyle.Right, 600);
        }

        public override string Baslik => "Antrenman programı";
        public override bool SilmeDestekleniyor => true;

        private AntrenmanProgrami? Secili => (Gorunum.GetFocusedRow() as ProgramSatiri)?.Program;

        protected override async Task<IList> SatirlariGetirAsync(Oturum oturum)
        {
            if (!uyelerYuklendi)
            {
                Kutular.UyeleriDoldur(cmbUye, (await oturum.Uyeler.TumunuGetirAsync()).Where(u => u.Aktif));
                uyelerYuklendi = true;
            }

            if (Kutular.SeciliId(cmbUye) is not int uyeId)
                return new List<ProgramSatiri>();
            return (await oturum.Programlar.UyeninProgramlariAsync(uyeId)).Select(p => new ProgramSatiri(p)).ToList();
        }

        protected override void SecimDegisti()
        {
            // Henüz kaydedilmemiş öneri, listedeki seçim yüzünden silinmesin
            if (!yeniOneri && Secili != null)
                memProgram.Text = Satirla(Secili.Icerik);
        }

        private async Task OlusturAsync()
        {
            if (Kutular.SeciliId(cmbUye) is not int uyeId)
            {
                Mesaj.Uyari(this, "Önce program hazırlanacak üyeyi seçin.");
                return;
            }

            ProgramIstegi istek = new ProgramIstegi
            {
                UyeId = uyeId,
                Hedef = (AntrenmanHedefi)cmbHedef.EditValue,
                Seviye = (DeneyimSeviyesi)cmbSeviye.EditValue,
                HaftalikGun = (int)spnGun.Value,
                SeansDakika = (int)spnSure.Value,
                EkNot = txtNot.Text
            };

            // Cevap beklenirken üye değişirse öneri yanlış kişiye kaydedilebilir; panel kilitlenir
            UstPanel.Enabled = false;
            try
            {
                await CalistirAsync(async oturum =>
                {
                    string oneri = await oturum.Programlar.OnerAsync(istek);
                    memProgram.Text = Satirla(oneri);
                    yeniOneri = true;
                });
            }
            finally
            {
                UstPanel.Enabled = true;
            }
        }

        private async Task KaydetAsync()
        {
            if (Kutular.SeciliId(cmbUye) is not int uyeId)
            {
                Mesaj.Uyari(this, "Önce üyeyi seçin.");
                return;
            }
            if (await CalistirAsync(o => o.Programlar.KaydetAsync(uyeId, (AntrenmanHedefi)cmbHedef.EditValue, memProgram.Text, yeniOneri)))
            {
                yeniOneri = false;
                await YenileAsync();
                Mesaj.Bilgi(this, "Program kaydedildi.");
            }
        }

        public override async Task SilAsync()
        {
            AntrenmanProgrami? program = Secili;
            if (program == null)
                return;
            await SilVeYenileAsync($"{program.OlusturmaTarihi:dd.MM.yyyy HH:mm} tarihli program silinsin mi?", o => o.Programlar.SilAsync(program.Id));
            if (Secili == null && !yeniOneri)
                memProgram.Text = "";
        }

        // PDF olarak liste değil, kutudaki programın kendisi alınır (üyeye verilmek üzere)
        public override void PdfAktar(string dosyaYolu)
        {
            string metin = memProgram.Text.Trim();
            if (metin.Length == 0)
                throw new Core.Istisnalar.IsKuraliHatasi("Önce bir program seçin veya oluşturun.");
            PdfYazici.MetinKaydet("Antrenman Programı - " + cmbUye.Text, metin, dosyaYolu);
        }

        private static string Satirla(string metin)
        {
            return metin.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}
