using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using SporSalonu.Core.Istisnalar;

namespace SporSalonu.UI.Altyapi
{
    // Kayıt pencerelerinin ortak atası. Alanları alt alta dizer, Kaydet/İptal düğmelerini ekler,
    // servisten gelen doğrulama hatasını ilgili kutuda gösterir. Türeyen form KaydetAsync metodunu yazar.
    public abstract class KayitFormu : XtraForm
    {
        private readonly TableLayoutPanel duzen = new TableLayoutPanel();
        private readonly SimpleButton btnKaydet = new SimpleButton { Text = "Kaydet" };
        private readonly SimpleButton btnIptal = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
        private readonly DXErrorProvider hatalar = new DXErrorProvider();
        private readonly Dictionary<string, BaseEdit> alanlar = new Dictionary<string, BaseEdit>();

        protected KayitFormu(string baslik)
        {
            Text = baslik;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            hatalar.ContainerControl = this;

            duzen.AutoSize = true;
            duzen.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            duzen.ColumnCount = 2;
            duzen.Padding = new Padding(Kutular.Px(12));
            duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Controls.Add(duzen);

            btnKaydet.Click += btnKaydet_Click;
        }

        protected abstract Task KaydetAsync(Oturum oturum);

        // alan: servisin DogrulamaHatasi içinde bildirdiği alan adı ile aynı olmalı
        protected T Alan<T>(string alan, T kutu, bool zorunlu = true) where T : BaseEdit
        {
            LabelControl etiket = new LabelControl { Text = zorunlu ? alan + " *" : alan };
            etiket.Margin = new Padding(0, Kutular.Px(9), Kutular.Px(14), 0);
            kutu.Width = Kutular.Px(320);
            kutu.Margin = new Padding(0, Kutular.Px(3), Kutular.Px(18), Kutular.Px(3));
            duzen.Controls.Add(etiket);
            duzen.Controls.Add(kutu);
            alanlar[alan] = kutu;
            return kutu;
        }

        protected void Bilgi(string yazi)
        {
            LabelControl etiket = new LabelControl { AutoSizeMode = LabelAutoSizeMode.Vertical, Width = Kutular.Px(320), Text = yazi };
            etiket.Margin = new Padding(0, Kutular.Px(6), 0, Kutular.Px(6));
            duzen.Controls.Add(new LabelControl());
            duzen.Controls.Add(etiket);
        }

        protected override void OnLoad(EventArgs e)
        {
            FlowLayoutPanel dugmeler = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, Kutular.Px(10), Kutular.Px(15), 0)
            };
            foreach (SimpleButton dugme in new[] { btnKaydet, btnIptal })
            {
                dugme.Size = new Size(Kutular.Px(100), Kutular.Px(28));
                dugmeler.Controls.Add(dugme);
            }
            duzen.Controls.Add(new LabelControl());
            duzen.Controls.Add(dugmeler);

            AcceptButton = btnKaydet;
            CancelButton = btnIptal;
            ClientSize = duzen.PreferredSize;
            base.OnLoad(e);
        }

        private async void btnKaydet_Click(object? sender, EventArgs e)
        {
            hatalar.ClearErrors();
            btnKaydet.Enabled = false;
            try
            {
                using Oturum oturum = new Oturum();
                await KaydetAsync(oturum);
                DialogResult = DialogResult.OK;
            }
            catch (DogrulamaHatasi hata)
            {
                if (alanlar.TryGetValue(hata.Alan, out BaseEdit? kutu))
                {
                    hatalar.SetError(kutu, hata.Message, ErrorType.Critical);
                    kutu.Focus();
                }
                Mesaj.Uyari(this, hata.Message);
            }
            catch (Exception hata)
            {
                Mesaj.Hata(this, hata);
            }
            finally
            {
                btnKaydet.Enabled = true;
            }
        }

        // Kutudan bir kayıt seçilmemişse ilgili alanı işaretleten hata fırlatır (veritabanındaki Id'ler 1'den başlar)
        protected static int ZorunluSecim(BaseEdit kutu, string alan)
        {
            int id = Kutular.SeciliId(kutu) ?? 0;
            if (id == 0)
                throw new DogrulamaHatasi(alan, $"{alan} seçilmeli.");
            return id;
        }
    }
}
