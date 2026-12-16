using HT_SECIM.Core;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace HT_SECIM.UI
{
    public partial class SceneCard : UserControl
    {
        private static readonly Color KartZemin = Color.FromArgb(37, 57, 80);
        private static readonly Color SeciliZemin = Color.FromArgb(26, 77, 112);
        private static readonly Color SessizVer = Color.FromArgb(46, 78, 90);

        /// <summary> Karta tiklandi -> sag panel bu sahneye gecsin </summary>
        public event SceneCardEvent OnCardClicked;

        /// <summary> Karttaki VER butonu </summary>
        public event SceneCardEvent OnVerClicked;

        /// <summary> Karttaki AL butonu </summary>
        public event SceneCardEvent OnAlClicked;

        /// <summary> Sag tik -> Resim Ata </summary>
        public event SceneCardEvent OnImageAssign;

        /// <summary> Sag tik -> Resmi Kaldir </summary>
        public event SceneCardEvent OnImageRemove;

        private SceneInfo scene;
        private static readonly Font KucukBaslik = Tema.Yazi(9F, FontStyle.Bold);
        private static readonly Font NormalBaslik = Tema.Yazi(10F, FontStyle.Bold);
        private SceneState state = SceneState.Bos;
        private bool isSelected = false;

        public SceneCard()
        {
            InitializeComponent();

            // Kartin her yeri secim icin tiklanabilir (VER/AL butonlari haric).
            this.Click += Card_Click;
            pic_thumb.Click += Card_Click;
            lbl_name.Click += Card_Click;
            lbl_no.Click += Card_Click;
            lbl_on.Click += Card_Click;

            btn_ver.Click += Ver_Click;
            btn_al.Click += Al_Click;

            DoubleBuffered = true;
            Tema.Dugme(btn_al, Tema.Al, Color.White);
            pnl_durum.Click += Card_Click;
            State = SceneState.Bos;
        }

        /// <summary>
        /// Sag tik menusunu (Resim Ata / Kaldir) acar veya tamamen kaldirir.
        /// Resimler bir kere yerlestikten sonra kapatilir, reji yanlislikla silemez.
        /// </summary>
        [System.ComponentModel.DefaultValue(false)]
        public bool ImageMenuEnabled
        {
            get { return this.ContextMenuStrip != null; }
            set
            {
                if (value) BuildContextMenu();
                else ClearContextMenu();
            }
        }

        private bool darKart;

        public void KartBoyutu(int genislik)
        {
            int h = (genislik - 12) * 9 / 16;
            Size = new Size(genislik, h + 62);
            bool dar = genislik < 245;
            if (dar != darKart)
            {
                int fark = dar ? -10 : 10;
                lbl_no.Width += fark;
                lbl_name.Left += fark;
                lbl_name.Width -= 2 * fark;
                btn_ver.Left -= fark;
                btn_ver.Width += fark;
                lbl_name.Font = dar ? KucukBaslik : NormalBaslik;
                darKart = dar;
            }
        }

        private void OnizlemeyiSigdir()
        {
            // Durum satırı için resmi küçült. AL ve VER ayrı konumlarda kalır.
            int ust = state == SceneState.Bos ? 6 : lbl_on.Bottom + 3;
            pic_thumb.Height += pic_thumb.Top - ust;
            pic_thumb.Top = ust;
            lbl_on.Width = IsOnAir ? btn_al.Left - lbl_on.Left - 4 : Width - 2 * lbl_on.Left;
        }

        public void VeriyiKontrolEt(bool veriVar)
        {
            if (btn_ver.Enabled == veriVar) return;
            btn_ver.Enabled = veriVar;
            VerDugmesiniBoya();
        }

        private void VerDugmesiniBoya()
        {
            bool belirgin = IsSelected || state == SceneState.Hazir;
            Color renk = !btn_ver.Enabled ? Tema.Pasif : belirgin ? Tema.Ver : SessizVer;
            Tema.Dugme(btn_ver, renk, belirgin ? Color.White : Color.FromArgb(183, 240, 223));
            btn_ver.FlatAppearance.MouseOverBackColor = Tema.Ver;
        }

        private void ClearContextMenu()
        {
            this.ContextMenuStrip      = null;
            pic_thumb.ContextMenuStrip = null;
            lbl_name.ContextMenuStrip  = null;
            lbl_no.ContextMenuStrip    = null;
        }

        private void BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            menu.Items.Add("Resim Ata...", null, delegate
            {
                if (OnImageAssign != null) OnImageAssign(this);
            });

            menu.Items.Add("Resmi Kaldir", null, delegate
            {
                if (OnImageRemove != null) OnImageRemove(this);
            });

            this.ContextMenuStrip      = menu;
            pic_thumb.ContextMenuStrip = menu;
            lbl_name.ContextMenuStrip  = menu;
            lbl_no.ContextMenuStrip    = menu;
        }

        #region Ozellikler

        // Form tasarımında veri kaynağına erişmeden kartın başlığı gösterilir.
        public string TasarimNo
        {
            get { return lbl_no.Text; }
            set { lbl_no.Text = value; }
        }

        public string TasarimAdi
        {
            get { return lbl_name.Text; }
            set { lbl_name.Text = value; }
        }

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public SceneInfo Scene
        {
            get { return scene; }
            set { scene = value; ApplyScene(); }
        }

        /// <summary> Sahnenin engine uzerindeki durumu: BOS / HAZIR / YAYINDA </summary>
        [System.ComponentModel.DefaultValue(SceneState.Bos)]
        public SceneState State
        {
            get { return state; }
            set
            {
                state = value;

                lbl_on.Visible = state != SceneState.Bos;
                lbl_on.Text = IsOnAir ? "YAYINDA" : "HAZIR";
                lbl_on.BackColor = IsOnAir ? Tema.Yayinda : Tema.Hazir;
                lbl_on.ForeColor = IsOnAir ? Color.White : Tema.Metin;
                btn_al.Visible = btn_al.Enabled = IsOnAir;
                toolTip.SetToolTip(btn_ver, IsOnAir ? "Yayındaki verileri güncelle" : "Sahneyi yayına ver");
                OnizlemeyiSigdir();
                KartiBoya();
            }
        }

        /// <summary> Bu sahne yayinda mi </summary>
        public bool IsOnAir
        {
            get { return state == SceneState.Yayinda; }
        }

        /// <summary> Sag panelde acik olan sahne mi </summary>
        [System.ComponentModel.DefaultValue(false)]
        public bool IsSelected
        {
            get { return isSelected; }
            set
            {
                if (isSelected == value) return;
                isSelected = value;
                KartiBoya();
            }
        }

        private void KartiBoya()
        {
            BackColor = lbl_name.BackColor = isSelected ? SeciliZemin : KartZemin;
            lbl_no.BackColor = BackColor;
            lbl_no.ForeColor = isSelected ? Color.White : Tema.KartPaneliMetin;
            pnl_durum.BackColor = isSelected ? Color.DeepSkyBlue : BackColor;
            VerDugmesiniBoya();
        }

        // Kısa etiket yalnızca kartta kullanılır. Yeni veya düzenlenmiş adlar aynen görünür.
        public static string KartAdi(SceneInfo sahne)
        {
            switch (sahne.Name)
            {
                case "BAR GRAFIK MILLETVEKILI": return "Bar grafik · Milletvekili";
                case "BAR GRAFIK PARTILER": return "Bar grafik · Partiler";
                case "CUMHUR ICI ISTATISTIK VEKIL": return "Cumhur · Vekil sayısı";
                case "CUMHUR ICI ISTATISTIK ORAN": return "Cumhur · Oy oranı";
                case "MILLET ICI ISTATISTIK VEKIL": return "Millet · Vekil sayısı";
                case "MILLET ICI ISTATISTIK ORAN": return "Millet · Oy oranı";
                case "CB HARITA ARTAN AZALAN": return "CB · Artan ve azalan";
                case "CB HARITA SEHIRLER": return "CB · Şehirler";
                case "CB HARITA TR GENELI": return "CB · Türkiye geneli";
                case "MV HARITA ARTAN AZALAN": return "MV · Artan ve azalan";
                case "MV HARITA PARTILER TR GENELI": return "MV · Türkiye geneli";
                case "MV HARITA SEHIRLER": return "MV · Şehirler";
                case "MV MECLIS TR GENELI": return "Meclis · Partiler";
                case "MV MECLIS TR GENELI ITTIFAK": return "Meclis · İttifaklar";
                case "CB YILLIK KARSILASTIRMA 2LI": return "CB · İki yıl kıyası";
                case "IKILI KARSILASTIRMA": return "İkili karşılaştırma";
                case "MV IKILI KIYASLAMA": return "MV · İkili kıyaslama";
                case "MV PARTILER IKI SECIM KIYAS": return "MV · İki seçim kıyası";
                case "MV PARTILER IKI SECIM BAR": return "MV · İki seçim grafiği";
                case "YILLIK KARSILASTIRMA 2LI": return "İki yıl kıyası";
                case "YILLIK KARSILASTIRMA 3LU": return "Üç yıl kıyası";
                default: return sahne.Name;
            }
        }

        #endregion

        private void ApplyScene()
        {
            if (scene == null)
            {
                lbl_no.Text = "";
                lbl_name.Text = "";
                return;
            }

            lbl_no.Text = scene.No.ToString("00");
            lbl_name.Text = KartAdi(scene);
            btn_ver.AccessibleName = scene.Name + " VER";
            btn_al.AccessibleName = scene.Name + " AL";

            string tip = scene.Name + Environment.NewLine + scene.FullPath;
            toolTip.SetToolTip(lbl_name, tip);
            toolTip.SetToolTip(pic_thumb, tip);

            LoadThumbnail();
        }

        /// <summary> Resim dosyasi disaridan degistiginde cagrilir. </summary>
        public void RefreshThumbnail()
        {
            if (scene != null) LoadThumbnail();
        }

        // Designer hiçbir seçim dosyası veya servis açmaz. Yerel önizleme varsa kullanılır.
        protected override void OnCreateControl()
        {
            base.OnCreateControl();
            if (scene != null || pic_thumb.Image != null) return;
            if (!DesignMode && System.ComponentModel.LicenseManager.UsageMode !=
                System.ComponentModel.LicenseUsageMode.Designtime) return;
            int no;
            if (!int.TryParse(TasarimNo, out no)) return;
            try
            {
                Uri kaynak = new Uri(typeof(SceneCard).Assembly.CodeBase);
                if (!kaynak.IsFile || kaynak.IsUnc) return;
                string klasor = Path.GetDirectoryName(kaynak.LocalPath);
                string yol = Path.Combine(klasor, "thumbs", no.ToString("00") + ".png");
                if (!File.Exists(yol)) return;
                using (Image resim = Image.FromFile(yol))
                    pic_thumb.Image = Kucult(resim, 384, 216);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Tasarım önizlemesi açılamadı: " + ex.Message);
            }
        }

        private void LoadThumbnail()
        {
            if (pic_thumb.Image != null)
            {
                pic_thumb.Image.Dispose();
                pic_thumb.Image = null;
            }

            string path = scene.ThumbnailPath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;

            try
            {
                // Dosyayi kilitlemeden yukle, boylece operator resmi degistirebilir.
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (Image kaynak = Image.FromStream(fs))
                {
                    // Ekran goruntuleri tam boy geliyor; bellekte kart boyutunda tutuyoruz.
                    // (21 adet 1920x1080 bitmap yuzlerce MB eder, yayin makinesinde gereksiz yuk.)
                    pic_thumb.Image = Kucult(kaynak, 384, 216);
                }
            }
            catch (Exception ex)
            {
                CLog.Error("THUMBNAIL YUKLENEMEDI", path + " | " + ex.Message);
            }
        }

        private static Bitmap Kucult(Image kaynak, int genislik, int yukseklik)
        {
            if (genislik < 1) genislik = 1;
            if (yukseklik < 1) yukseklik = 1;

            Bitmap hedef = new Bitmap(genislik, yukseklik);

            using (Graphics g = Graphics.FromImage(hedef))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(kaynak, new Rectangle(0, 0, genislik, yukseklik));
            }

            return hedef;
        }

        #region Olaylar

        private void Card_Click(object sender, EventArgs e)
        {
            if (OnCardClicked != null) OnCardClicked(this);
        }

        private void Ver_Click(object sender, EventArgs e)
        {
            if (OnVerClicked != null) OnVerClicked(this);
        }

        private void Al_Click(object sender, EventArgs e)
        {
            if (OnAlClicked != null) OnAlClicked(this);
        }

        #endregion
    }

    public delegate void SceneCardEvent(SceneCard card);

    /// <summary> Sahnenin engine uzerindeki durumu </summary>
    public enum SceneState
    {
        /// <summary> Engine'e yuklenmedi </summary>
        Bos = 0,

        /// <summary> Yuklendi ve verisi yazildi, ekranda gorunmuyor (HAZIRLA) </summary>
        Hazir = 1,

        /// <summary> Yayinda (VER) </summary>
        Yayinda = 2
    }
}
