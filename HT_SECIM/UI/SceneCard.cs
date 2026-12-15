using HT_SECIM.Core;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace HT_SECIM.UI
{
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
            pic_thumb.BackColor = Tema.UstSerit;
            pic_thumb.SizeMode = PictureBoxSizeMode.Zoom;
            Margin = new Padding(7);
            Cursor = Cursors.Hand;
            lbl_on.Font = Tema.Yazi(9F, FontStyle.Bold);
            lbl_name.Dock = DockStyle.None;
            lbl_name.Font = NormalBaslik;
            lbl_name.AutoEllipsis = true;
            lbl_name.UseMnemonic = false;
            lbl_name.TextAlign = ContentAlignment.MiddleLeft;
            lbl_name.ForeColor = Color.White;
            lbl_no.Font = Tema.Yazi(10F, FontStyle.Bold);
            btn_ver.Font = btn_al.Font = Tema.Yazi(9F, FontStyle.Bold);
            Tema.Dugme(btn_al, Tema.Al, Color.White);
            pnl_durum.Click += Card_Click;
            State = SceneState.Bos;
        }

        /// <summary>
        /// Sag tik menusunu (Resim Ata / Kaldir) acar veya tamamen kaldirir.
        /// Resimler bir kere yerlestikten sonra kapatilir, reji yanlislikla silemez.
        /// </summary>
        public bool ImageMenuEnabled
        {
            get { return this.ContextMenuStrip != null; }
            set
            {
                if (value) BuildContextMenu();
                else ClearContextMenu();
            }
        }

        public void KartBoyutu(int genislik)
        {
            SuspendLayout();
            int h = (genislik - 12) * 9 / 16;
            Size = new Size(genislik, h + 62);
            bool dar = genislik < 245;
            int dugme = dar ? 46 : 56;
            int sol = dar ? 34 : 44;
            lbl_no.SetBounds(2, h + 14, sol - 2, 34);
            lbl_name.Font = dar ? KucukBaslik : NormalBaslik;
            lbl_name.SetBounds(sol, h + 7, genislik - dugme - sol - 10, 48);
            btn_ver.SetBounds(genislik - dugme - 8, h + 14, dugme, 34);
            pnl_durum.SetBounds(0, Height - 3, Width, 3);
            OnizlemeyiSigdir();
            ResumeLayout();
        }

        private void OnizlemeyiSigdir()
        {
            // Durum satırı için resmi küçült. AL ve VER ayrı konumlarda kalır.
            int ust = state == SceneState.Bos ? 6 : 38;
            pic_thumb.SetBounds(6, ust, Width - 12, Height - 56 - ust);
            lbl_on.SetBounds(6, 5, Width - (IsOnAir ? 72 : 12), 30);
            btn_al.SetBounds(Width - 62, 5, 56, 30);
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

        public SceneInfo Scene
        {
            get { return scene; }
            set { scene = value; ApplyScene(); }
        }

        /// <summary> Sahnenin engine uzerindeki durumu: BOS / HAZIR / YAYINDA </summary>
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
}
