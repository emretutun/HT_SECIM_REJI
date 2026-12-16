using HT_SECIM.Core;
using HT_SECIM.Data;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using HT_SECIM.UI;
using System.Collections.Generic;

namespace HT_SECIM
{
    public partial class Form1 : Form
    {
        /// <summary>
        /// Kart resimlerini sag tikla atama/silme ozelligi.
        /// Resimler yerlestikten sonra false yapilip derlenir; reji kartlara mudahale edemez.
        /// </summary>
        private static readonly bool RESIM_DUZENLEME = false;

        /// <summary>
        /// Ham komut satiri ve log konsolu.
        ///
        /// Komut kutusu engine'e ne yazilirsa onu gonderiyor; gelistirirken sart
        /// ama yayin makinesinde rejinin oraya yanlislikla bir sey yazmasi ekrani
        /// dusurebilir. O yuzden ikisi de bu bayragin arkasinda.
        ///
        /// Dosyaya loglama bundan bagimsiz, her zaman calisiyor (LOG klasoru).
        /// </summary>
        private static readonly bool GELISTIRICI_MODU = false;

        private static readonly Color BTN_GREEN    = Tema.Ver;
        private static readonly Color BTN_RED      = Tema.Al;
        private static readonly Color BTN_YELLOW   = Tema.HazirlaBtn;
        private static readonly Color BTN_DISABLED = Tema.Pasif;

        private readonly VizEngine engine = new VizEngine();
        private readonly VizCommander commander;
        private readonly List<SceneCard> cards = new List<SceneCard>();
        private readonly ToolTip headTip = new ToolTip();

        /// <summary> Sahne no -> kontrol sayfasi. Sayfalar bir kere olusturulup saklanir,
        /// boylece operatorun girdigi degerler sahne degistirince kaybolmaz. </summary>
        private readonly Dictionary<int, UserControl> pages = new Dictionary<int, UserControl>();

        private Label lbl_page_bos = null;

        private SceneCard selectedCard = null;
        private SceneCard onAirCard = null;

        public Form1()
        {
            InitializeComponent();
            commander = new VizCommander(engine);
        }

        #region Form olaylari

        private void Form1_Load(object sender, EventArgs e)
        {
            CLog.DebugMode = true;
            CLog.DetailLog = true;
            // Konsol gizliyken satirlari kuyruga alip 250 ms'de bir islemek bos is;
            // dosyaya loglama bundan bagimsiz, her zaman calisiyor.
            if (GELISTIRICI_MODU)
            {
                CLog.OnLogWritten += CLog_OnLogWritten;
                LogKonsolunuKur();
            }
            CLog.Log("UYGULAMA BASLADI", Application.ProductVersion);

            SceneRepository.Load();
            EngineRepository.Load();
            CommandRepository.Load();
            ApiAyarlari.Load();

            VeriyiIlkYukle();

            CLog.Log("CONFIG YUKLENDI",
                SceneRepository.Scenes.Count + " sahne / " + EngineRepository.Engines.Count + " engine");

            BuildSceneCards();

            cmb_engine.Items.Clear();
            foreach (EngineInfo en in EngineRepository.Engines)
                cmb_engine.Items.Add(en);

            if (cmb_engine.Items.Count > 0) cmb_engine.SelectedIndex = 0;

            engine.OnConnected += Engine_OnConnected;
            engine.OnDisconnected += Engine_OnDisconnected;
            engine.OnReddedildi += Engine_OnReddedildi;

            btn_head_hazirla.Click += btn_head_hazirla_Click;
            btn_head_ver.Click     += btn_head_ver_Click;
            btn_head_al.Click      += btn_head_al_Click;

            UpdateConnectionUI();

            TemayiUygula();
            OperatorPaneliniKur();
            AramayiKur();
            KlavyeyiKur();
            VeriKaynaginiKur();

            chk_ac.CheckedChanged += NabizKutulari_Degisti;
            chk_hb.CheckedChanged += NabizKutulari_Degisti;

            // Acilista listedeki ilk sahne secili gelsin.
            if (cards.Count > 0) Card_OnCardClicked(cards[0]);
            else UpdateHead();

            // En sona: NabziKur kutulari isaretleyip gerekiyorsa baglaniyor.
            NabziKur();
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            logZamanlayici.Stop();
            NabziDurdur();
            VeriKaynagi.Durdur();

            engine.Disconnect();
            CLog.Log("UYGULAMA KAPANDI");
            CLog.Kapat();
        }

        #endregion

        #region Veri kaynagi

        // Örnek veri yalnızca açıkça seçilen yerel modda kullanılabilir.
        private void VeriyiIlkYukle()
        {
            if (!ApiAyarlari.ApiKullan)
            {
                if (ApiAyarlari.YerelSecildi) DataService.Load();
                return;
            }

            if (File.Exists(ConfigPaths.CacheFile) && DataService.DosyadanYukle(ConfigPaths.CacheFile)
                && VeriVar)
            {
                CLog.Log("VERI ONBELLEKTEN", ConfigPaths.CacheFile);
                return;
            }
            CLog.Log("API BEKLENIYOR", "Geçerli önbellek yok. İlk veri gelene kadar HAZIRLA ve VER kapalı.");
        }

        private static bool VeriVar
        {
            get { return DataService.Yuklendi && DataService.Veri.Secimler.Count > 0 && DataService.Veri.Iller.Count > 0; }
        }

        private void VeriKaynaginiKur()
        {
            lbl_veri.Click += lbl_veri_Click;

            VeriKaynagi.OnYeniVeri += VeriKaynagi_OnYeniVeri;
            VeriKaynagi.OnDurum    += VeriKaynagi_OnDurum;

            UyariyiKur();

            VeriKaynagi.Baslat();
            VeriGostergesiniTazele();
        }

        /// <summary>
        /// Arka planda yeni veri cozuldu. Nesneyi yerine koymak index
        /// sozluklerini bastan kuruyor; bu is UI thread'inde yapilmali,
        /// yoksa tam o anda okuyan bir sahne sayfasi yarim tablo gorur.
        /// </summary>
        private void VeriKaynagi_OnYeniVeri(SecimVerisi veri, int surum, DateTime guncelleme)
        {
            SafeInvoke(delegate
            {
                bool ilkVeri = !VeriVar;
                DataService.Uygula(veri);
                if (ilkVeri && selectedCard != null)
                {
                    ShowPage(selectedCard.Scene);
                    UpdateHead();
                }

                SayfalariVeridenTazele();

                yeniVeriVar = true;
                VeriGostergesiniTazele();
            });
        }

        /// <summary>
        /// Olusturulmus butun sayfalarin kutularini yeni veriyle doldurur.
        /// Sadece arayuz tazelenir; yayindaki grafik VER'e basilana kadar
        /// eski degerlerle kalir.
        /// </summary>
        private void SayfalariVeridenTazele()
        {
            foreach (UserControl page in pages.Values)
            {
                IScenePage sp = page as IScenePage;
                if (sp == null) continue;

                try
                {
                    sp.VeriYenilendi();
                    yayinaGitmeyen.Add(sp.Scene.No);
                }
                catch (Exception ex)
                {
                    CLog.Error("SAYFA TAZELENEMEDI", sp.Scene.Name + " | " + ex.Message);
                }
            }

            CLog.Log("SAYFALAR VERIDEN TAZELENDI", pages.Count + " sayfa");

            UyariyiTazele();
        }

        /// <summary>
        /// Kutulari yeni veriyle tazelenmis ama VER'e henuz basilmamis
        /// sahneler. Yayindaki grafik bunlarda hala eski degerleri gosteriyor.
        /// </summary>
        private readonly HashSet<int> yayinaGitmeyen = new HashSet<int>();

        /// <summary> Son HAZIRLA / VER'i engine'e gitmeyen sahneler. </summary>
        private readonly HashSet<int> gonderilemeyen = new HashSet<int>();

        private const string UYARI_YENI_VERI =
            "VERİ GÜNCELLENDİ  —  Yeni verileri yayına basmak için tekrar VER'e basınız.";

        private const string UYARI_GITMEDI =
            "YAYINA GİTMEDİ  —  Viz Engine bağlı değil ya da komut gönderilemedi. Bağlantıyı kontrol edip tekrar deneyin.";

        private const string UYARI_STAGE =
            "SAHNE OKUNAMADI  —  Animasyonlu değerler yazılamadığı için sahne hazırlanmadı. Tekrar HAZIRLA / VER'e basınız.";

        /// <summary> "Gitmedi" seridinde varsayilandan farkli metin gosterilecek sahneler. </summary>
        private readonly Dictionary<int, string> gitmediMetni = new Dictionary<int, string>();

        /// <summary>
        /// Bazi degerleri sahneye YAZILAMAYAN sahneler (stage kanali / container
        /// bulunamadi): sahne no -> serit metni. Kart durumu degismez ama
        /// operator ekrandaki o degerlerin eski olabilecegini gormeli.
        /// </summary>
        private readonly Dictionary<int, string> eksikVeri = new Dictionary<int, string>();

        /// <summary> Sahnenin su anki eksik listesi (ad ad). </summary>
        private readonly Dictionary<int, string> eksikImza = new Dictionary<int, string>();

        /// <summary>
        /// Operatorun gorup kapattigi eksik listesi. Ayni liste tekrar ederse
        /// (sahnede kalici olarak eksik bir kanal) serit her VER'de yeniden
        /// cikmaz; liste DEGISIRSE cikar.
        /// </summary>
        private readonly Dictionary<int, string> eksikKapatilan = new Dictionary<int, string>();

        private static readonly System.Text.RegularExpressions.Regex YER_TUTUCU =
            new System.Text.RegularExpressions.Regex(@"\{(KANAL|YOL):([^:}]+):([^}]+)\}");

        /// <summary> Cozulemeyen komutlardan operatorun okuyabilecegi eksik listesi cikarir. </summary>
        private void EksikVeriyiIsle(SceneInfo scene, List<string> cozulemeyen)
        {
            if (scene == null) return;

            List<string> adlar = new List<string>();

            foreach (string komut in cozulemeyen)
            {
                foreach (System.Text.RegularExpressions.Match m in YER_TUTUCU.Matches(komut))
                {
                    string ad = m.Groups[1].Value == "YOL"
                        ? m.Groups[2].Value + "/" + m.Groups[3].Value
                        : m.Groups[2].Value;

                    if (!adlar.Contains(ad)) adlar.Add(ad);
                }
            }

            if (adlar.Count == 0)
            {
                eksikVeri.Remove(scene.No);
                eksikImza.Remove(scene.No);
                eksikKapatilan.Remove(scene.No);
                return;
            }

            adlar.Sort(StringComparer.Ordinal);
            string imza = string.Join(",", adlar.ToArray());

            eksikImza[scene.No] = imza;

            string kapatilan;
            if (eksikKapatilan.TryGetValue(scene.No, out kapatilan) && kapatilan == imza)
            {
                eksikVeri.Remove(scene.No);
                return;
            }

            string ilkler = string.Join(", ", adlar.GetRange(0, Math.Min(4, adlar.Count)).ToArray());
            if (adlar.Count > 4) ilkler += " (+" + (adlar.Count - 4) + ")";

            eksikVeri[scene.No] = "VERİ EKSİK YAZILDI  —  " + adlar.Count +
                " değer sahneye yazılamadı: " + ilkler + ". Ekranda bu değerler eski olabilir.";

            System.Media.SystemSounds.Exclamation.Play();
        }


        /// <summary> Sayfa alaninin ustunde, yeni veri VER'i bekliyorsa gorunen serit. </summary>
        private void UyariyiKur()
        {
            headTip.SetToolTip(lbl_veri_uyari, "Tıklayınca uyarı kapanır");

            // Reji yeni degeri yayina vermek istemiyorsa uyariyi elle kapatabilsin.
            lbl_veri_uyari.Click += delegate
            {
                if (redUyarisi != null)
                {
                    // En ustteki uyari once kapanir. Sayac da sifirlanir:
                    // sonraki ret yeni bir uyari olarak cikar.
                    redUyarisi = null;
                    redSayisi = 0;
                }
                else if (vizUyarisi != null)
                {
                    vizUyarisi = null;
                }
                else if (selectedCard != null)
                {
                    // Once "gitmedi" seridi kapanir; altinda bekleyen yeni veri
                    // uyarisi varsa o gorunur.
                    int no = selectedCard.Scene.No;

                    if (gonderilemeyen.Remove(no))
                    {
                        gitmediMetni.Remove(no);
                    }
                    else if (eksikVeri.Remove(no))
                    {
                        // Operator gordu: ayni liste icin bir daha cikmasin.
                        string imza;
                        if (eksikImza.TryGetValue(no, out imza)) eksikKapatilan[no] = imza;
                    }
                    else
                    {
                        yayinaGitmeyen.Remove(no);
                    }
                }

                UyariyiTazele();
            };

        }

        /// <summary>
        /// Besleme uyarisi seridi. Ilk uyari yaziliyor, fazlasi "+N" ve
        /// ustune gelince tam liste. Uyari kalkinca serit kendiliginden kapanir.
        /// </summary>
        private void BeslemeUyarisiniTazele()
        {
            if (lbl_besleme_uyari == null) return;

            string[] u = VeriKaynagi.BeslemeUyarilari;
            bool goster = ApiAyarlari.ApiKullan && VeriKaynagi.Durum == KaynakDurumu.Bagli && u.Length > 0;

            if (goster)
            {
                lbl_besleme_uyari.Text = "BESLEME UYARISI  —  " + u[0] +
                                         (u.Length > 1 ? "   (+" + (u.Length - 1) + ")" : "");
                headTip.SetToolTip(lbl_besleme_uyari, string.Join("\n", u) +
                    "\n\nEkrandaki bu rakamlar eski olabilir. Ayrıntı: beslemenin konsolu / /durum sayfası.");
            }

            if (lbl_besleme_uyari.Visible != goster)
            {
                lbl_besleme_uyari.Visible = goster;
                if (goster) lbl_besleme_uyari.SendToBack();
            }
        }

        /// <summary> Secili sahne yeni veriyi henuz yayina vermediyse uyari gorunur. </summary>
        private void UyariyiTazele()
        {
            if (lbl_veri_uyari == null) return;

            bool gitmedi = selectedCard != null && gonderilemeyen.Contains(selectedCard.Scene.No);
            bool goster = gitmedi ||
                          (selectedCard != null && yayinaGitmeyen.Contains(selectedCard.Scene.No));

            // Ayni serit uc is goruyor. Oncelik: Viz yeniden baglandi (hangi
            // kart secili olursa olsun), sonra "gitmedi", sonra yeni veri.
            // Ilk ikisi kirmizi.
            string ustUyari = redUyarisi ?? vizUyarisi;
            bool viz = ustUyari != null;
            bool kirmizi = viz || gitmedi;

            string eksik = null;
            bool eksikVar = !kirmizi && selectedCard != null &&
                            eksikVeri.TryGetValue(selectedCard.Scene.No, out eksik);

            goster = goster || viz || eksikVar;

            string gitmediYazi = UYARI_GITMEDI;
            if (gitmedi) gitmediMetni.TryGetValue(selectedCard.Scene.No, out gitmediYazi);

            lbl_veri_uyari.Text      = viz ? ustUyari
                                     : gitmedi ? (gitmediYazi ?? UYARI_GITMEDI)
                                     : eksikVar ? eksik
                                     : UYARI_YENI_VERI;
            lbl_veri_uyari.BackColor = kirmizi ? Tema.Al
                                     : eksikVar ? Color.FromArgb(214, 96, 20)
                                     : Tema.Hazir;
            lbl_veri_uyari.ForeColor = (kirmizi || eksikVar) ? Color.White : Color.Black;

            lbl_veri_uyari.Visible = goster;

            // Dock sirasi z-sirasinin tersi: serit en arkada olmali ki
            // Fill sayfa onun altindaki alani kaplasin, ustune binmesin.
            if (goster) lbl_veri_uyari.SendToBack();
        }

        private void VeriKaynagi_OnDurum(KaynakDurumu durum, string aciklama)
        {
            SafeInvoke(VeriGostergesiniTazele);
        }

        /// <summary> Reji henuz tazelemediyse gosterge yaniyor. </summary>
        private bool yeniVeriVar = false;

        /// <summary>
        /// Ust seritteki veri gostergesi.
        ///
        /// Yeni veri geldiginde sayfalardaki kutular kendiliginden tazeleniyor
        /// ama yayindaki ekran oynamiyor. Gosterge yanar, reji VER ile yeni
        /// degerleri yayina yansitir.
        /// </summary>
        private void VeriGostergesiniTazele()
        {
            BeslemeUyarisiniTazele();

            if (!ApiAyarlari.ApiKullan)
            {
                lbl_veri.Text = !ApiAyarlari.YerelSecildi ? "VERİ AYARI HATALI" : VeriVar ? "YEREL VERİ" : "YEREL VERİ YOK";
                lbl_veri.BackColor = VeriVar ? Tema.Bos : Tema.Al;
                return;
            }

            headTip.SetToolTip(lbl_veri, null);

            switch (VeriKaynagi.Durum)
            {
                case KaynakDurumu.Kopuk:
                    lbl_veri.Text = VeriVar ? "API YOK · SON VERİ" : "API YOK · DENENİYOR";
                    lbl_veri.BackColor = Tema.Al;
                    headTip.SetToolTip(lbl_veri, ApiAyarlari.YenidenDene + " sn'de bir yeniden bağlanılıyor. Tıklayınca hemen denenir.");
                    break;

                case KaynakDurumu.Bagli:
                    if (yeniVeriVar)
                    {
                        lbl_veri.Text = "YENİ VERİ  " + VeriKaynagi.SonGuncelleme.ToString("HH:mm");
                        lbl_veri.BackColor = Tema.Hazir;
                        lbl_veri.ForeColor = Color.Black;
                        return;
                    }

                    lbl_veri.Text = "API  ·  " + VeriKaynagi.SonGuncelleme.ToString("HH:mm:ss");
                    lbl_veri.BackColor = Tema.Ver;
                    break;

                default:
                    lbl_veri.Text = VeriVar ? "ÖNBELLEK · API BEKLENİYOR" : "VERİ BEKLENİYOR";
                    lbl_veri.BackColor = Tema.Bos;
                    break;
            }

            lbl_veri.ForeColor = Color.White;
        }

        /// <summary> Gostergeye tiklayinca acik sayfa veriden tazelenir. </summary>
        private void lbl_veri_Click(object sender, EventArgs e)
        {
            // API kopukken tiklamak araligi beklemeden yeniden dener.
            if (ApiAyarlari.ApiKullan && VeriKaynagi.Durum == KaynakDurumu.Kopuk)
            {
                CLog.Log("OPERATOR", "API YENIDEN DENE");
                VeriKaynagi.SimdiKontrolEt();
                return;
            }

            if (selectedCard == null || !VeriVar) return;

            IScenePage sayfa = GetPage(selectedCard.Scene) as IScenePage;
            if (sayfa == null) return;

            sayfa.VeriYenilendi();

            yeniVeriVar = false;
            VeriGostergesiniTazele();

            CLog.Log("SAYFA VERIDEN TAZELENDI", selectedCard.Scene.Name);
        }

        #endregion

        #region Gorunum

        /// <summary>
        /// Bağlantı, yayın durumları ve geliştirici görünümünü günceller.
        /// </summary>
        private void TemayiUygula()
        {
            Tema.Uygula(cmb_engine);
            Tema.Uygula(pnl_cmd);
            Tema.Uygula(lst_log);

            pnl_left.BackColor = Tema.KartPaneli;
            pnl_sol.BackColor  = Tema.KartPaneli;
            pnl_page.BackColor = Tema.Zemin;
            pnl_top.BackColor  = Tema.UstSerit;
            pnl_head.BackColor = Color.White;

            lbl_onair.BackColor      = Tema.Bos;
            lbl_onair.ForeColor      = Color.White;
            lbl_head_no.ForeColor    = Color.White;

            Tema.Dugme(btn_connect, Tema.Yuzey, Tema.Metin);
            Tema.Dugme(btn_head_hazirla, BTN_YELLOW, Color.Black);
            Tema.Dugme(btn_head_ver, BTN_GREEN, Color.White);
            Tema.Dugme(btn_head_al, BTN_RED, Color.White);

            // Ham komut satiri ve log konsolu yayin makinesinde gorunmez.
            pnl_cmd.Visible = GELISTIRICI_MODU;
            lst_log.Visible = GELISTIRICI_MODU;

            if (!GELISTIRICI_MODU) CLog.Log("GELISTIRICI MODU KAPALI", "komut satiri ve log konsolu gizli");
        }

        #endregion

        #region Arama ve klavye

        private void AramayiKur()
        {
            txt_ara.Text = ARAMA_IPUCU;
            txt_ara.ForeColor = Tema.KartPaneliMetin;

            txt_ara.GotFocus  += delegate { IpucunuKaldir(); };
            txt_ara.LostFocus += delegate { IpucunuKoy(); };
            txt_ara.TextChanged += delegate { KartlariSuz(); };
        }

        private const string ARAMA_IPUCU = "Tüm sahnelerde ara";

        private void IpucunuKaldir()
        {
            if (txt_ara.Text != ARAMA_IPUCU) return;

            txt_ara.Text = "";
            txt_ara.ForeColor = Color.White;
        }

        private void IpucunuKoy()
        {
            if (txt_ara.Text.Length > 0) return;

            txt_ara.Text = ARAMA_IPUCU;
            txt_ara.ForeColor = Tema.KartPaneliMetin;
        }

        /// <summary> Arama kutusundaki gercek metin (ipucu yaziysa bos). </summary>
        private string AramaMetni
        {
            get
            {
                string metin = txt_ara.Text.Trim();
                return (metin == ARAMA_IPUCU) ? "" : metin;
            }
        }

        // Arama bütün grupları kapsar. Sekme seçmek sahne veya yayın durumunu değiştirmez.
        private void KartlariSuz()
        {
            string arama = AramaAnahtari(AramaMetni);
            int adet = 0;
            pnl_left.SuspendLayout();
            pnl_left.AutoScrollPosition = Point.Empty;
            foreach (SceneCard kart in cards)
            {
                bool uyuyor = arama.Length > 0 ? Uyuyor(kart.Scene, arama)
                    : seciliGrup == null || GrupAdi(kart.Scene) == seciliGrup;
                kart.Visible = uyuyor;
                if (uyuyor) adet++;
            }

            eslesmeYok.Visible = adet == 0;
            sahneSayisi.Text = adet + (arama.Length > 0 ? " sonuç" : " sahne");
            SekmeleriBoya(arama.Length > 0);
            pnl_left.ResumeLayout(true);
        }

        private static string AramaAnahtari(string metin)
        {
            return (metin ?? "").ToUpperInvariant().Replace('İ', 'I').Replace('ı', 'I')
                .Replace('Ş', 'S').Replace('Ğ', 'G').Replace('Ö', 'O').Replace('Ü', 'U').Replace('Ç', 'C');
        }

        private static bool Uyuyor(SceneInfo sahne, string aramaBuyuk)
        {
            if (sahne == null) return false;

            if (sahne.No.ToString() == aramaBuyuk || sahne.No.ToString("00") == aramaBuyuk) return true;
            if (AramaAnahtari(sahne.Name).IndexOf(aramaBuyuk, StringComparison.Ordinal) >= 0) return true;
            if (AramaAnahtari(SceneCard.KartAdi(sahne)).Contains(aramaBuyuk)) return true;
            if (AramaAnahtari(sahne.SceneName).IndexOf(aramaBuyuk, StringComparison.Ordinal) >= 0) return true;

            return false;
        }

        /// <summary>
        /// Reji fareyle calismaz: F1 HAZIRLA, F2 VER, F3 AL, Ctrl+F arama,
        /// Esc aramayi temizler. Arama kutusunda Enter ilk karti secer.
        /// </summary>
        private void KlavyeyiKur()
        {
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;

            txt_ara.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.KeyCode != Keys.Enter) return;

                e.SuppressKeyPress = true;

                foreach (SceneCard kart in cards)
                {
                    if (!kart.Visible) continue;

                    Card_OnCardClicked(kart);
                    break;
                }
            };
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F)
            {
                txt_ara.Focus();
                txt_ara.SelectAll();
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.Escape)
            {
                if (AramaMetni.Length == 0) return;

                txt_ara.Clear();
                if (!txt_ara.Focused) IpucunuKoy();
                e.SuppressKeyPress = true;
                return;
            }

            if (selectedCard == null) return;

            switch (e.KeyCode)
            {
                case Keys.F1:
                    if (btn_head_hazirla.Enabled) btn_head_hazirla_Click(sender, EventArgs.Empty);
                    break;

                case Keys.F2:
                    if (btn_head_ver.Enabled) btn_head_ver_Click(sender, EventArgs.Empty);
                    break;

                case Keys.F3:
                    if (btn_head_al.Enabled) btn_head_al_Click(sender, EventArgs.Empty);
                    break;

                default:
                    return;
            }

            e.SuppressKeyPress = true;
        }

        #endregion

        #region Sahne kartlari


        private void BuildSceneCards()
        {
            pnl_left.SuspendLayout();
            SceneCard[] tasarimKartlari = { kart1, kart2, kart3, kart4, kart5, kart6 };
            foreach (SceneCard kart in tasarimKartlari) kart.Visible = false;
            cards.Clear();
            foreach (SceneInfo s in SceneRepository.Scenes)
            {
                SceneCard card = cards.Count < tasarimKartlari.Length
                    ? tasarimKartlari[cards.Count] : new SceneCard();
                card.Visible = true;
                card.Scene = s;

                card.OnCardClicked += Card_OnCardClicked;
                card.OnVerClicked  += Card_OnVerClicked;
                card.OnAlClicked   += Card_OnAlClicked;
                if (RESIM_DUZENLEME)
                {
                    card.ImageMenuEnabled = true;
                    card.OnImageAssign += Card_OnImageAssign;
                    card.OnImageRemove += Card_OnImageRemove;
                }

                cards.Add(card);
                if (card.Parent == null) pnl_left.Controls.Add(card);
            }

            eslesmeYok.SendToBack();
            pnl_left.ResumeLayout();
            CLog.Log("SAHNE KARTLARI OLUSTURULDU",
                cards.Count + " kart");
        }

        private void Card_OnCardClicked(SceneCard card)
        {
            foreach (SceneCard c in cards) c.IsSelected = (c == card);
            selectedCard = card;
            if (AramaMetni.Length > 0) seciliGrup = GrupAdi(card.Scene);

            UpdateHead();
            ShowPage(card.Scene);

            CLog.Log("SAHNE SECILDI", card.Scene.No + " - " + card.Scene.Name);
        }

        /// <summary> HAZIRLA -> sahneyi engine'e yukle + verisini yaz (komutlar sonraki adimlarda) </summary>
        private bool PrepareCard(SceneCard card)
        {
            if (card == null || !VeriVar) return false;
            if (card.State == SceneState.Yayinda) return true;

            CLog.Log("HAZIRLA", card.Scene.Name, card.Scene.FullPath);

            RetUyarisiniSil();

            // Engine bagli degilse sahne yuklenemez. Kart "hazir" gorunurse
            // operator sahnenin motorda oldugunu sanar; durum degismiyor.
            if (!commander.BagliMi)
            {
                CLog.Error("HAZIRLA GONDERILMEDI (engine bagli degil)", card.Scene.FullPath);
                Gonderilemedi(card);
                return false;
            }

            // Once gonder, sonra kartlari bosalt: HAZIRLA gitmediyse (sablon yok,
            // baglanti koptu) motorda hala onceki sahne duruyor, onun karti
            // "yayinda / hazir" gorunmeye devam etmeli.
            if (!commander.Hazirla(card.Scene))
            {
                Gonderilemedi(card, RetMetni(commander.SonRet));
                return false;
            }

            // MAIN_LAYER'a tek sahne yuklenebiliyor: yeni sahne oncekini motordan dusuruyor.
            // Diger kartlar "hazir" gorunmeye devam ederse, olmayan container'lara komut
            // gonderilip "failed to process command" hatalari aliniyor.
            DigerKartlariBosalt(card);

            // Sahne yuklendikten sonra stage agacini oku: animasyon kanallarinin id'leri
            // her yuklemede degisebiliyor, keyframe hedeflerini yazabilmek icin lazim.
            commander.StageOku();

            // Stage okunamadiysa animasyonlu degerler (barlar, sayaclar) yazilamaz:
            // sahne tasarim degerleriyle yayina girerdi. Kart hazir olmaz,
            // operator yeniden dener.
            if (!commander.StageOkundu)
            {
                CLog.Error("HAZIRLA TAMAMLANMADI (stage okunamadi)", card.Scene.FullPath);

                // Kart daha once HAZIR idiyse de artik degil: sahne bastan
                // yuklendi ve kanallari bilinmiyor. HAZIR kalirsa VER stage'i
                // yeniden okumadan yayina verirdi.
                card.State = SceneState.Bos;

                Gonderilemedi(card, UYARI_STAGE);
                return false;
            }

            // Sahne tasarim halinde geldi: sayfanin "bunu zaten yazmistim" kayitlari
            // artik gecersiz, hepsini bastan yazmasi gerekiyor.
            IScenePage sayfa = GetPage(card.Scene) as IScenePage;
            if (sayfa != null) sayfa.Sifirla();

            VeriGonder(card.Scene);

            card.State = SceneState.Hazir;
            UpdateHead();
            gonderilemeyen.Remove(card.Scene.No);
            UyariyiTazele();

            return true;
        }

        /// <summary>
        /// HAZIRLA ya da VER engine'e gitmedi: kartin durumu degismez, sayfanin
        /// ustunde kirmizi serit cikar. Operator bastigi dugmenin yayina
        /// yansimadigini log'a bakmadan gorsun.
        /// </summary>
        private void Gonderilemedi(SceneCard card, string metin = null)
        {
            // Serit secili karta gore gosteriliyor: baska bir kartin dugmesine
            // basildiysa o kart secilir, yoksa uyari gorunmezdi.
            if (selectedCard != card) Card_OnCardClicked(card);

            gonderilemeyen.Add(card.Scene.No);

            if (metin == null) gitmediMetni.Remove(card.Scene.No);
            else gitmediMetni[card.Scene.No] = metin;

            System.Media.SystemSounds.Hand.Play();

            UyariyiTazele();
            UpdateHead();
        }

        /// <summary> Karttaki VER -> sahne yayina alinir (komutlar sonraki adimlarda) </summary>
        private void Card_OnVerClicked(SceneCard card)
        {
            if (!VeriVar) return;
            bool gitti;
            string ret = null;   // Viz VER'i reddettiyse sebebi

            // Karttaki VER'e, kart SECILMEDEN basilabilir. Sayfa kutulari ilk
            // kez ekrana gelince doluyor: hic acilmamis sayfa bos kutularla
            // yayina girerdi. Kart once secilir; sayfasi acilir, veriden dolar
            // ve operator yayina gideni (ve uyarilarini) gorur.
            if (selectedCard != card) Card_OnCardClicked(card);

            RetUyarisiniSil();

            // Baglanti yoksa hicbir sey gonderme. Yoksa sayfanin butun veri
            // komutlari (meclis sahnesinde 600'den fazla) tek tek denenir ve
            // her biri error loguna ayri bir satir yazar.
            if (card.State != SceneState.Bos && !commander.BagliMi)
            {
                CLog.Error("VER GONDERILMEDI (engine bagli degil)", card.Scene.No + " - " + card.Scene.Name);
                Gonderilemedi(card);
                return;
            }

            if (card.State == SceneState.Bos)
            {
                // Sahne motorda yok: yukle, stage'i oku, verileri yaz, sonra goster + IN oynat.
                if (!PrepareCard(card)) return;

                CLog.Log("VER", card.Scene.Name, card.Scene.FullPath);
                gitti = commander.Ver(card.Scene);
                ret = commander.SonRet;

                if (gitti) GorunurkenYaz(card.Scene);
            }
            else if (card.State == SceneState.Hazir)
            {
                // Sahne yuklu ama ekranda degil. Operator HAZIRLA'dan sonra il degistirmis
                // olabilir; sahne gizli oldugu icin veriyi rahatca tazeleyip aciyoruz.
                VeriGonder(card.Scene);

                CLog.Log("VER", card.Scene.Name, card.Scene.FullPath);
                gitti = commander.Ver(card.Scene);
                ret = commander.SonRet;

                if (gitti) GorunurkenYaz(card.Scene);
            }
            else
            {
                // Sahne ZATEN YAYINDA. IN'i bastan oynatmak ekrani goz kirptiriyor,
                // onun yerine alt director'leri oynatip sadece degerleri tazeliyoruz.
                // Goz zaten acik, ACTIVE komutuna gerek yok.
                // Veri + tetikleme TEK pakette gidiyor; ayri ayri gonderilince
                // yeni degerler animasyondan once bir an ekranda goruluyor.
                CLog.Log("VER (guncelleme)", card.Scene.Name, card.Scene.FullPath);
                List<string> atlanan;
                gitti = commander.Guncelle(card.Scene, VeriKomutlari(card.Scene), out atlanan);

                if (!gitti || atlanan.Count > 0)
                {
                    // Paket gitmedi ya da bazi komutlar cozulemedigi icin pakete
                    // girmedi: sayfanin "sahneye yazdim" kaydi (meclis koltuk
                    // renkleri) o komutlar icin gecersiz.
                    GitmeyenleriBildir(card.Scene, atlanan, !gitti);

                    if (gitti)
                        CLog.Error("VERI EKSIK GONDERILDI",
                            atlanan.Count + " komut cozulemedi | " + card.Scene.FullPath);
                }
                else
                {
                    EksikVeriyiIsle(card.Scene, atlanan);   // bos liste: eksik kalmadi
                }
            }

            // VER engine'e gitmedi (baglanti yok / kopuk): kart yayinda
            // GORUNMEMELI ve "yeni veri VER bekliyor" uyarisi kalkmamali.
            // Zaten yayindaki kart yayinda kalir, ekranda eski degerleriyle.
            if (!gitti)
            {
                CLog.Error("VER GONDERILMEDI", card.Scene.No + " - " + card.Scene.Name);
                Gonderilemedi(card, RetMetni(ret));
                return;
            }

            gonderilemeyen.Remove(card.Scene.No);

            // Sahne yeniden yayina alindi: "Viz yeniden baglandi" uyarisi isini gordu.
            vizUyarisi = null;

            // Kutulardaki yeni degerler artik yayinda.
            yayinaGitmeyen.Remove(card.Scene.No);

            SetOnAir(card);
            UyariyiTazele();
        }

        /// <summary> Karttaki AL -> sahne yayindan cikarilir, bellekte hazir kalir </summary>
        private void Card_OnAlClicked(SceneCard card)
        {
            // Yayinda olmayan bir sahnenin AL'i digerini dusurmesin.
            if (card.State != SceneState.Yayinda) return;

            CLog.Log("AL", card.Scene.Name, card.Scene.FullPath);
            // AL gitmediyse sahne hala ekranda: kart yayinda kalmali, yoksa
            // operator yayindan ciktigini sanar.
            if (!commander.Al(card.Scene))
            {
                CLog.Error("AL GONDERILMEDI", card.Scene.No + " - " + card.Scene.Name);
                Gonderilemedi(card, RetMetni(commander.SonRet));
                return;
            }

            gonderilemeyen.Remove(card.Scene.No);
            UyariyiTazele();

            // AL sahneyi motordan dusuruyor; kart artik hazir degil, bostan basliyor.
            card.State = SceneState.Bos;
            SetOnAir(null);
        }

        /// <summary>
        /// Motorda tek sahne durabildigi icin, bir sahne yuklenince digerlerinin
        /// durumu BOS'a doner. Yayindaki baska bir sahne varsa yayin gostergesi de duser.
        /// </summary>
        private void DigerKartlariBosalt(SceneCard yuklenen)
        {
            foreach (SceneCard c in cards)
            {
                if (c == yuklenen) continue;
                if (c.State == SceneState.Bos) continue;

                CLog.Detail("KART BOSALTILDI", c.Scene.No + " - " + c.Scene.Name +
                    " (motora " + yuklenen.Scene.Name + " yuklendi)");

                c.State = SceneState.Bos;

                // Sahne motordan dustu: onun "gitmedi" uyarisi da anlamini yitirdi.
                gonderilemeyen.Remove(c.Scene.No);
            }

            if (onAirCard != null && onAirCard != yuklenen)
            {
                onAirCard = null;
                YayinBilgisi();
            }
        }

        private void SetOnAir(SceneCard card)
        {
            // Yayindaki eski sahne bellekte hazir kalir, bostan baslamaz.
            foreach (SceneCard c in cards)
                if (c != card && c.State == SceneState.Yayinda) c.State = SceneState.Hazir;

            if (card != null) card.State = SceneState.Yayinda;

            onAirCard = card;
            lbl_onair.BackColor = (card == null) ? Tema.Bos : Tema.Yayinda;
            UpdateHead();
        }

        /// <summary> Sag tik -> Resim Ata: secilen dosyayi thumbs klasorune dogru adla kopyalar. </summary>
        private void Card_OnImageAssign(SceneCard card)
        {
            if (card == null || card.Scene == null) return;

            if (string.IsNullOrEmpty(card.Scene.Thumbnail))
            {
                MessageBox.Show("Bu sahne icin scenes dosyasinda resim adi tanimli degil.",
                    "Resim Ata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = card.Scene.No + " - " + card.Scene.Name + "  icin resim sec";
                dlg.Filter = "Resim dosyalari|*.png;*.jpg;*.jpeg;*.bmp|Tum dosyalar|*.*";

                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    if (!Directory.Exists(ConfigPaths.ThumbsFolder))
                        Directory.CreateDirectory(ConfigPaths.ThumbsFolder);

                    // Kart resmi dosyayi kilitlemedigi icin uzerine yazabiliyoruz.
                    File.Copy(dlg.FileName, card.Scene.ThumbnailPath, true);

                    card.RefreshThumbnail();
                    CLog.Log("RESIM ATANDI", card.Scene.Name + " <- " + dlg.FileName);
                }
                catch (Exception ex)
                {
                    CLog.Error("RESIM ATANAMADI", card.Scene.Name + " | " + ex.Message);
                    MessageBox.Show("Resim kopyalanamadi: " + ex.Message,
                        "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Card_OnImageRemove(SceneCard card)
        {
            if (card == null || card.Scene == null) return;

            try
            {
                if (File.Exists(card.Scene.ThumbnailPath))
                    File.Delete(card.Scene.ThumbnailPath);

                card.RefreshThumbnail();
                CLog.Log("RESIM KALDIRILDI", card.Scene.Name);
            }
            catch (Exception ex)
            {
                CLog.Error("RESIM SILINEMEDI", card.Scene.Name + " | " + ex.Message);
            }
        }

        #endregion

        #region Sahne kontrol sayfalari

        /// <summary> Sahnenin sayfasini dondurur; ilk istekte olusturur. Sayfasi yoksa null. </summary>
        private UserControl GetPage(SceneInfo scene)
        {
            if (scene == null) return null;

            UserControl page;
            if (pages.TryGetValue(scene.No, out page)) return page;

            page = scene.No == 1 ? barGrafik : ScenePageFactory.Create(scene);

            if (page != null)
            {
                IScenePage sp = page as IScenePage;
                if (sp != null) sp.Scene = scene;

                page.Dock = DockStyle.None;
                page.Location = new Point(8, 8);

                // Sayfalarin Designer'inda acik renkler var; tema burada uygulaniyor,
                // boylece yeni bir sayfa eklendiginde renk icin hicbir sey yapmak gerekmiyor.
                Tema.Uygula(page);

                if (page.Parent == null) editor.Controls.Add(page);
            }

            pages[scene.No] = page;   // null da saklanir, her seferinde yeniden denenmesin
            return page;
        }

        /// <summary> Sahnenin sayfasinin urettigi komutlar. Sayfasi yoksa bos liste. </summary>
        /// <summary>
        /// Sahne az once ekrana verildi: gizliyken yazildiginda etkisi olmayan
        /// komutlari (pasta dilimleri) bir kez daha gonderir. Animasyon yeni
        /// basladigi icin fark ekranda gorunmez.
        /// </summary>
        private void GorunurkenYaz(SceneInfo scene)
        {
            int sayi = 0;

            foreach (string komut in VeriKomutlari(scene))
            {
                if (!VizYazim.GorunurkenTekrarlanir(komut)) continue;

                if (commander.GonderHam(komut)) sayi++;
            }

            if (sayi > 0) CLog.Detail("GORUNURKEN YAZILDI", sayi + " komut | " + scene.FullPath);
        }

        private List<string> VeriKomutlari(SceneInfo scene)
        {
            IScenePage page = GetPage(scene) as IScenePage;
            if (page == null) return new List<string>();

            List<string> komutlar = page.VeriKomutlari();
            return komutlar ?? new List<string>();
        }

        /// <summary>
        /// Sayfa "bunu sahneye yazdim" diye durum tutuyor olabilir (meclis
        /// koltuk renkleri). Gitmeyen komutlar ona bildirilir.
        ///
        /// Baglanti yuzunden gitmeyen varsa hangisinin ulastigi bilinemez:
        /// kayit tamamen unutturulur, bir sonraki VER hepsini bastan yazar.
        /// Yalnizca cozulemeyenler varsa (sahnede o nesne yok - kalici durum)
        /// sayfa sadece o komutlari unutur; yoksa tek eksik kanal yuzunden her
        /// VER'de 600 koltuk bastan gonderilirdi.
        /// </summary>
        private void GitmeyenleriBildir(SceneInfo scene, List<string> cozulemeyen, bool baglantiSorunu)
        {
            // Baglanti sorununda liste eksiktir; onu "gitmedi" seridi anlatir.
            if (!baglantiSorunu) EksikVeriyiIsle(scene, cozulemeyen);

            UserControl kontrol = GetPage(scene);

            IScenePage sayfa = kontrol as IScenePage;
            IKomutTakibi takip = kontrol as IKomutTakibi;

            if (baglantiSorunu || takip == null)
            {
                // Sahne motorda duruyor: takip eden sayfa yalnizca hafizasini
                // siler (ekranda ne kaldigini bilmeye devam eder).
                if (takip != null) takip.HafizayiSil();
                else if (sayfa != null) sayfa.Sifirla();
                return;
            }

            foreach (string komut in cozulemeyen) takip.Gitmedi(komut);
        }

        /// <summary> Sahnenin sayfasindaki degerleri Viz'e yazar. </summary>
        private void VeriGonder(SceneInfo scene)
        {
            List<string> komutlar = VeriKomutlari(scene);
            if (komutlar.Count == 0) return;

            int gitmeyen = 0;
            List<string> cozulemeyen = new List<string>();

            foreach (string komut in komutlar)
            {
                bool cozulemedi;
                if (commander.GonderHam(komut, out cozulemedi)) continue;

                gitmeyen++;
                if (cozulemedi) cozulemeyen.Add(komut);
            }

            if (gitmeyen > 0)
            {
                GitmeyenleriBildir(scene, cozulemeyen, gitmeyen > cozulemeyen.Count);

                CLog.Error("VERI EKSIK GONDERILDI",
                    gitmeyen + " / " + komutlar.Count + " komut gitmedi | " + scene.FullPath);
                return;
            }

            EksikVeriyiIsle(scene, cozulemeyen);   // bos liste: eksik kalmadi

            CLog.Log("VERI GONDERILDI", komutlar.Count + " komut", scene.FullPath);
        }

        private void ShowPage(SceneInfo scene)
        {
            editor.SuspendLayout();
            editor.AutoScrollPosition = Point.Empty;

            UserControl page = VeriVar ? GetPage(scene) : null;

            foreach (Control c in editor.Controls)
                c.Visible = (c == page);

            if (page == null)
            {
                EnsurePlaceholder();

                lbl_page_bos.Text = !VeriVar
                    ? (ApiAyarlari.ApiKullan ? "İlk API verisi bekleniyor" : ApiAyarlari.YerelSecildi ? "Yerel veri yüklenemedi" : "Veri kaynağı ayarını kontrol edin") +
                        Environment.NewLine + "Veri gelince yayın düğmeleri açılacak."
                    : (scene == null)
                    ? ""
                    : scene.No + "  -  " + scene.Name + Environment.NewLine + Environment.NewLine +
                      "Bu sahne icin kontrol paneli henuz hazirlanmadi." + Environment.NewLine +
                      scene.FullPath;

                lbl_page_bos.Visible = true;
                lbl_page_bos.BringToFront();
            }
            else
            {
                if (lbl_page_bos != null) lbl_page_bos.Visible = false;

                page.BringToFront();

                IScenePage sp = page as IScenePage;
                if (sp != null) sp.SayfaAcildi();
            }

            UyariyiTazele();

            SayfayiSigdir();
            editor.ResumeLayout(true);
        }

        private void EnsurePlaceholder()
        {
            if (lbl_page_bos != null) return;

            lbl_page_bos = new Label();
            lbl_page_bos.Dock = DockStyle.Fill;
            lbl_page_bos.TextAlign = ContentAlignment.MiddleCenter;
            lbl_page_bos.Font = Tema.Yazi(11F, FontStyle.Regular);
            lbl_page_bos.ForeColor = Tema.SolukMetin;
            lbl_page_bos.BackColor = Color.Transparent;

            editor.Controls.Add(lbl_page_bos);
        }

        #endregion

        #region Sag panel ust serit

        /// <summary> Ust seridi secili sahneye gore gunceller. </summary>
        private void UpdateHead()
        {
            YayinBilgisi();
            if (selectedCard == null || selectedCard.Scene == null)
            {
                lbl_head_no.Text = "-";
                lbl_head_scene.Text = " -";
                lbl_head_onair.ForeColor = Tema.Bos;

                SetHeadButton(btn_head_hazirla, false, BTN_YELLOW, Color.Black);
                SetHeadButton(btn_head_ver, false, BTN_GREEN, Color.White);
                SetHeadButton(btn_head_al, false, BTN_RED, Color.White);
                return;
            }

            SceneInfo s = selectedCard.Scene;

            lbl_head_no.Text    = s.No.ToString("00");
            lbl_head_scene.Text = s.Name;
            headTip.SetToolTip(lbl_head_scene, s.FullPath);

            bool onAir = (selectedCard.State == SceneState.Yayinda);

            bool hazir = selectedCard.State == SceneState.Hazir;
            lbl_head_onair.Text = onAir ? "YAYINDA" : hazir ? "HAZIR" : "SEÇİLİ SAHNE";
            lbl_head_onair.BackColor = onAir ? Tema.Yayinda : hazir ? Tema.Hazir : Tema.Vurgu;
            lbl_head_onair.ForeColor = hazir ? Tema.Metin : Color.White;
            btn_head_ver.Text = onAir ? "F2   GÜNCELLE" : "F2   VER";

            SetHeadButton(btn_head_hazirla, VeriVar && !onAir, BTN_YELLOW, Color.Black);  // yayindayken yeniden yukleme yok
            SetHeadButton(btn_head_ver, VeriVar, BTN_GREEN, Color.White);
            SetHeadButton(btn_head_al, onAir, BTN_RED, Color.White);           // sadece yayindakini dusurebilir
        }

        /// <summary> Devre disi butonun rengi de sonsun, sadece yazisi degil. </summary>
        private static void SetHeadButton(Button button, bool enabled, Color activeColor, Color activeText)
        {
            button.Enabled = enabled;

            Tema.Dugme(button,
                enabled ? activeColor : BTN_DISABLED,
                enabled ? activeText  : Tema.PasifMetin);
        }

        private void btn_head_hazirla_Click(object sender, EventArgs e)
        {
            if (selectedCard == null) return;
            PrepareCard(selectedCard);
        }

        private void btn_head_ver_Click(object sender, EventArgs e)
        {
            if (selectedCard == null) return;
            Card_OnVerClicked(selectedCard);
        }

        private void btn_head_al_Click(object sender, EventArgs e)
        {
            if (selectedCard == null) return;
            Card_OnAlClicked(selectedCard);
        }

        #endregion

        #region Baglanti

        private void cmb_engine_SelectedIndexChanged(object sender, EventArgs e)
        {
            EngineInfo info = cmb_engine.SelectedItem as EngineInfo;

            // Nabiz thread'i ComboBox'a erisemez; secim alanda tutuluyor.
            seciliEngine = info;
        }

        private void btn_connect_Click(object sender, EventArgs e)
        {
            if (engine.isConnected)
            {
                CLog.Log("OPERATOR", "DISCONNECT");
                engine.Disconnect();
            }
            else
            {
                EngineInfo info = cmb_engine.SelectedItem as EngineInfo;
                if (info == null)
                {
                    MessageBox.Show("Once listeden bir engine sec.");
                    return;
                }

                CLog.Log("OPERATOR", "CONNECT " + info.IP + ":" + info.Port);
                engine.Connect(info);
            }

            UpdateConnectionUI();
        }

        /// <summary>
        /// Baglanti kurulunca: istenmisse secili sahneyi motora yukler.
        ///
        /// MAIN_LAYER'a ayni anda TEK sahne yuklenebildigi icin "hangi
        /// sahne" sorusunun tek makul cevabi operatorun sectigi karttir.
        /// Sahne yalnizca HAZIRLANIR, yayina verilmez - ekranda bir sey
        /// gorunmez, kart yesile doner.
        ///
        /// Zaten yayindaki bir kart varsa dokunulmuyor: baglanti yayin
        /// sirasinda tazelenirse ekrandaki grafik sifirlanmasin.
        /// </summary>
        private void Engine_OnConnected(VizEngine en)
        {
            SafeInvoke(delegate
            {
                UpdateConnectionUI();

                if (baglantiKoptu)
                {
                    baglantiKoptu = false;
                    YenidenBaglandi();
                }

                if (!CommandRepository.BaglanincaHazirla) return;
                if (selectedCard == null) return;
                if (onAirCard != null) return;
                if (selectedCard.State != SceneState.Bos) return;

                // Uygulama yayin sirasinda kapanip yeniden acilmis olabilir:
                // kartlarin hepsi BOS gorunur ama motorda yayindaki sahne durur.
                // HAZIRLA onu motordan dusurur ve grafik ekrandan gider.
                // Katman doluysa kendiligimizden dokunmuyoruz; operator karar verir.
                if (commander.KatmanDolu())
                {
                    CLog.Error("BAGLANINCA HAZIRLA YAPILMADI",
                        CommandRepository.Layer + " dolu - motorda yuklu sahne var, dokunulmadi");

                    vizUyarisi = UYARI_KATMAN_DOLU;
                    UyariyiTazele();
                    return;
                }

                CLog.Log("BAGLANINCA HAZIRLA", selectedCard.Scene.Name);
                PrepareCard(selectedCard);
            });
        }

        private const string UYARI_KATMAN_DOLU =
            "MOTORDA YÜKLÜ SAHNE VAR  —  Otomatik HAZIRLA yapılmadı. Ekranda grafik varsa HAZIRLA / VER onu düşürür; ekranı kontrol edip devam ediniz.";

        /// <summary> Viz'in reddettigi veri komutlari icin serit metni; null ise yok. </summary>
        private string redUyarisi;

        /// <summary> Serit acikken reddedilen komut sayisi. </summary>
        private int redSayisi;

        /// <summary>
        /// Viz bir veri komutunu reddetti ("ERROR ..."). Komut sokete yazildigi
        /// icin uygulama onu gitmis sayiyor; ama sahnede o deger DEGISMEDI.
        /// Operator log'a bakmadan gorsun diye kirmizi serit cikiyor.
        /// Arka plan thread'inden cagrilir.
        /// </summary>
        private void Engine_OnReddedildi(VizEngine en, string msg)
        {
            string sebep = VizCommander.RetSebebi(msg);

            SafeInvoke(delegate
            {
                bool ilk = redSayisi == 0;
                redSayisi++;

                redUyarisi = "VIZ KOMUTLARI REDDETTİ  —  " + redSayisi + " komut işlenmedi (" + sebep +
                             "). Ekrandaki değerler eksik ya da eski olabilir; Viz'i kontrol edip yeniden VER'e basınız.";

                // Tek VER'de yuzlerce ret gelebilir; ses bir kez.
                if (ilk) System.Media.SystemSounds.Hand.Play();

                UyariyiTazele();
            });
        }

        /// <summary>
        /// Yeni bir HAZIRLA / VER denemesi basliyor: onceki denemenin ret uyarisi
        /// silinir. Viz bu denemeyi de reddederse cevaplar islem bittikten sonra
        /// isleniyor ve serit yeniden cikiyor.
        /// </summary>
        private void RetUyarisiniSil()
        {
            if (redUyarisi == null) return;

            redUyarisi = null;
            redSayisi = 0;
            UyariyiTazele();
        }

        /// <summary> HAZIRLA / VER / AL'i Viz reddettiyse serit metni; reddetmediyse null (genel metin). </summary>
        private static string RetMetni(string sebep)
        {
            if (string.IsNullOrEmpty(sebep)) return null;

            return "VIZ KOMUTU REDDETTİ  —  " + sebep + ". Ekranda değişiklik olmadı; Viz'i kontrol edip yeniden deneyiniz.";
        }

        private void Engine_OnDisconnected(VizEngine en)
        {
            SafeInvoke(delegate
            {
                UpdateConnectionUI();

                // Motorda sahne varken koptuysa, geri gelince kartlarin
                // gosterdigi durum dogrulanmali.
                foreach (SceneCard c in cards)
                    if (c.State != SceneState.Bos) { baglantiKoptu = true; break; }
            });
        }

        /// <summary> Motorda sahne yukluyken baglanti koptu; geri gelince kontrol edilecek. </summary>
        private bool baglantiKoptu;

        /// <summary> Baglanti geri gelince gosterilen serit metni; null ise yok. </summary>
        private string vizUyarisi;

        private const string UYARI_VIZ_BOS =
            "VIZ YENİDEN BAŞLADI  —  Motorda sahne yok, ekranda grafik yok. Yeniden yayına almak için VER'e basınız.";

        private const string UYARI_VIZ_KONTROL =
            "VIZ BAĞLANTISI YENİDEN KURULDU  —  Ekranı kontrol edin; grafik görünmüyorsa AL, sonra VER'e basınız.";

        /// <summary>
        /// Baglanti, motorda sahne varken kopup geri geldi. Iki ihtimal var:
        /// ag kesintisi (sahne hala motorda) ya da Viz yeniden basladi (motor
        /// bos). Ikincisinde kartlar "yayinda / hazir" gorunmeye devam ederse
        /// operator VER'e basar ve olmayan sahneye yalnizca guncelleme gider.
        ///
        /// Motora soruluyor: katman bossa kartlar BOS'a cekilir. Sahne duruyorsa
        /// ya da ogrenilemiyorsa kartlara dokunulmaz, operator uyarilir.
        /// Her durumda sayfalarin "sahneye yazdim" kayitlari silinir: bir
        /// sonraki VER butun degerleri bastan yazar.
        /// </summary>
        private void YenidenBaglandi()
        {
            foreach (SceneCard c in cards)
            {
                if (c.State == SceneState.Bos) continue;

                Control kontrol = GetPage(c.Scene);
                IScenePage sayfa = kontrol as IScenePage;
                IKomutTakibi takip = kontrol as IKomutTakibi;

                // Sahne motorda duruyor olabilir (asagida soruluyor). Yeniden
                // yuklenirse HAZIRLA zaten Sifirla cagirir.
                if (takip != null) takip.HafizayiSil();
                else if (sayfa != null) sayfa.Sifirla();
            }

            bool? yuklu = commander.SahneYukluMu();

            if (yuklu == false)
            {
                CLog.Error("VIZ YENIDEN BASLAMIS", "motorda sahne yok, kartlar bosaltildi");

                foreach (SceneCard c in cards)
                    if (c.State != SceneState.Bos) c.State = SceneState.Bos;

                onAirCard = null;
                YayinBilgisi();

                vizUyarisi = UYARI_VIZ_BOS;
            }
            else
            {
                CLog.Error("VIZ BAGLANTISI YENIDEN KURULDU",
                    yuklu == true ? "sahne motorda duruyor, kart durumlari korundu"
                                  : "sahnenin motorda olup olmadigi ogrenilemedi, kart durumlari korundu");

                vizUyarisi = UYARI_VIZ_KONTROL;
            }

            System.Media.SystemSounds.Hand.Play();

            UpdateHead();
            UyariyiTazele();
        }

        #region Otomatik baglanti ve nabiz

        /// <summary>
        /// Nabiz zamanlayicisi ARKA PLANDA calisiyor.
        ///
        /// Yoklama komutu cevap beklediginden UI thread'inde olsaydi
        /// baglanti koptugunda arayuz zaman asimi boyunca donardi.
        /// </summary>
        private System.Threading.Timer nabizZamanlayici;
        private volatile bool nabizCalisiyor;
        private int nabizMesgul;

        /// <summary> Arka plandaki nabiz thread'inin okudugu secili engine. </summary>
        private volatile EngineInfo seciliEngine;

        private void NabziKur()
        {
            chk_ac.Checked = EngineRepository.OtomatikBaglan;
            chk_hb.Checked = EngineRepository.Nabiz;

            // Kutu zaten o degerdeyse CheckedChanged tetiklenmez; alanlar
            // burada da doldurulyor ki olay sirasina bagli kalmasin.
            nabizAcOtomatik = chk_ac.Checked;
            nabizHbAcik     = chk_hb.Checked;

            seciliEngine = cmb_engine.SelectedItem as EngineInfo;

            nabizCalisiyor = true;

            int ms = Math.Max(3, EngineRepository.NabizAralik) * 1000;
            nabizZamanlayici = new System.Threading.Timer(NabizTik, null, ms, ms);

            CLog.Log("NABIZ KURULDU", EngineRepository.NabizAralik + " sn");

            // AC isaretliyse ilk tiki beklemeden baglaniliyor.
            if (chk_ac.Checked) OtomatikBaglan();
        }

        private void NabziDurdur()
        {
            nabizCalisiyor = false;
            if (nabizZamanlayici != null) nabizZamanlayici.Dispose();
        }

        /// <summary>
        /// Her tik iki is yapiyor:
        ///
        ///   AC acik ve bagli degilsek  -> baglanmayi dener.
        ///   HB acik ve bagliysak       -> hatti yoklar.
        ///
        /// Yoklama neden gerekli: TCP baglantisi karsi taraf sessizce
        /// olduğunde "bagli" gorunmeye devam edebiliyor. Soket acik ama
        /// motor cevap vermiyorsa uygulama komut gonderdigini sanip
        /// ekrani dondurur. Kucuk bir GET bunu ortaya cikariyor.
        /// </summary>
        private void NabizTik(object durum)
        {
            if (!nabizCalisiyor) return;

            // Onceki tik hala surerse bu tik atlaniyor.
            if (System.Threading.Interlocked.Exchange(ref nabizMesgul, 1) == 1) return;

            try
            {
                if (!engine.isConnected)
                {
                    if (nabizAcOtomatik) OtomatikBaglan();
                    return;
                }

                if (!nabizHbAcik) return;

                // Yan etkisi olmayan, birkac baytlik bir sorgu.
                if (engine.SendAndWait("VERSION GET", 4000) != null) return;

                CLog.Error("NABIZ ALINAMADI", "engine cevap vermiyor, baglanti kapatiliyor");

                engine.Disconnect();
                if (nabizAcOtomatik) OtomatikBaglan();
            }
            catch (Exception ex)
            {
                CLog.Error("NABIZ HATASI", ex.Message);
            }
            finally
            {
                System.Threading.Interlocked.Exchange(ref nabizMesgul, 0);
            }
        }

        /// <summary>
        /// Kutu durumlari arka plan thread'inden okunacagi icin alanda
        /// tutuluyor; Control.Checked'e baska thread'den erisilemez.
        /// </summary>
        private volatile bool nabizAcOtomatik;
        private volatile bool nabizHbAcik;

        private void NabizKutulari_Degisti(object sender, EventArgs e)
        {
            nabizAcOtomatik = chk_ac.Checked;
            nabizHbAcik     = chk_hb.Checked;

            CLog.Log("BAGLANTI SECENEGI",
                "AC " + (nabizAcOtomatik ? "açık" : "kapalı") +
                " / HB " + (nabizHbAcik ? "açık" : "kapalı"));
        }

        /// <summary>
        /// Listedeki secili engine'e baglanmayi dener.
        /// VizClient BeginConnect kullandigi icin bloklamiyor.
        /// </summary>
        private void OtomatikBaglan()
        {
            EngineInfo secili = seciliEngine;
            if (secili == null) return;

            CLog.Log("OTOMATIK BAGLANTI", secili.IP + ":" + secili.Port);
            engine.Connect(secili);
        }

        #endregion

        private void UpdateConnectionUI()
        {
            bool connected = engine.isConnected;

            btn_connect.Text = connected ? "BAĞLANTIYI KES" : "BAĞLAN";

            // Bagli degilken hicbir komut gitmiyor; gri yerine kirmizi, gozden kacmasin.
            lbl_status.Text = connected ? "VIZ BAĞLI" : "VIZ BAĞLI DEĞİL";
            lbl_status.BackColor = connected ? Tema.Ver : Tema.Al;
            lbl_status.ForeColor = Color.White;

            cmb_engine.Enabled = !connected;
        }

        #endregion

        #region Komut satiri (gecici test)

        private void btn_send_Click(object sender, EventArgs e)
        {
            string command = txt_command.Text.Trim();
            if (command.Length == 0) return;

            engine.SendWithResponse(command);
            txt_command.SelectAll();
            txt_command.Focus();
        }

        private void txt_command_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;

            e.SuppressKeyPress = true;
            btn_send_Click(sender, EventArgs.Empty);
        }

        #endregion

        #region Log konsolu

        /// <summary> Konsola yazilmayi bekleyen satirlar. </summary>
        private readonly List<string> logKuyrugu = new List<string>();

        private readonly Timer logZamanlayici = new Timer();

        /// <summary>
        /// Log satirlari dogrudan ListBox'a eklenmiyor, kuyruga giriyor.
        /// Tek pakette 200 komut gonderdigimizde her satir icin ayri ekleme +
        /// kaydirma yapmak ekrani 200 kez ciziyordu ve bu komutlar gonderilmeden
        /// once oldugu icin goruntuyu geciktiriyordu.
        /// </summary>
        private void CLog_OnLogWritten(string line)
        {
            lock (logKuyrugu) logKuyrugu.Add(line);
        }

        private void LogKonsolunuKur()
        {
            logZamanlayici.Interval = 250;
            logZamanlayici.Tick += LogKonsolunuTazele;
            logZamanlayici.Start();
        }

        private void LogKonsolunuTazele(object sender, EventArgs e)
        {
            string[] yeni;

            lock (logKuyrugu)
            {
                if (logKuyrugu.Count == 0) return;

                yeni = logKuyrugu.ToArray();
                logKuyrugu.Clear();
            }

            lst_log.BeginUpdate();

            if (lst_log.Items.Count + yeni.Length > 500) lst_log.Items.Clear();

            lst_log.Items.AddRange(yeni);
            lst_log.TopIndex = lst_log.Items.Count - 1;

            lst_log.EndUpdate();
        }

        /// <summary>
        /// Soket thread'inden gelen olaylari UI thread'ine tasir.
        /// (Bu olmadan "cross-thread operation" hatasi alinir.)
        /// </summary>
        private void SafeInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;

            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }

        #endregion


    }
}
