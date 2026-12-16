using HT_SECIM.Core;
using HT_SECIM.Data;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace HT_SECIM.UI
{
    /// <summary>
    /// Sahne 1 - BAR_GRAFIK_MILLETVEKILI_V2
    /// Cumhurbaskanligi bar grafigi: baslik, sehir, acilan sandik, katilim ve 4 aday.
    /// Aday slotlari SIRALAMA'dir: 1 = en cok oy alan.
    /// </summary>
    public partial class Page01_BarGrafik : UserControl, IScenePage
    {

        private static readonly CultureInfo TR = CultureInfo.GetCultureInfo("tr-TR");

        private readonly List<AdaySatiri> satirlar = new List<AdaySatiri>();
        private bool kuruldu = false;
        private bool yukleniyor = false;

        public SceneInfo Scene { set; get; }

        public Page01_BarGrafik()
        {
            InitializeComponent();
        }

        #region Kurulum

        private void Kur()
        {
            if (kuruldu) return;
            kuruldu = true;

            yukleniyor = true;

            // Bu sahne cumhurbaskanligi grafigi; sadece CB veri setleri listelensin.
            cmb_secim.Items.Clear();
            foreach (Secim secim in DataService.Veri.Secimler)
                if (secim.IsCB) cmb_secim.Items.Add(secim);

            if (cmb_secim.Items.Count > 0) cmb_secim.SelectedIndex = 0;

            cmb_ondalik.Items.Clear();
            cmb_ondalik.Items.AddRange(new object[] { "0", "1", "2", "3" });
            cmb_ondalik.SelectedIndex = 2;      // varsayilan: 2 hane

            SatirlariKur();

            ilSecici1.Yukle("ALFABE");
            ilSecici1.OnIlSecildi += IlSecici_OnIlSecildi;

            cmb_secim.SelectedIndexChanged   += Secim_Degisti;
            cmb_ondalik.SelectedIndexChanged += Ondalik_Degisti;
            btn_doldur.Click                 += Doldur_Click;

            yukleniyor = false;

            VeridenDoldur();
        }

        private void SatirlariKur()
        {
            ComboBox[] adaylar = { cmb_aday1, cmb_aday2, cmb_aday3, cmb_aday4 };
            TextBox[] oranlar = { txt_oran1, txt_oran2, txt_oran3, txt_oran4 };
            satirlar.Clear();
            for (int i = 0; i < adaylar.Length; i++)
            {
                ComboBox kutu = adaylar[i];
                kutu.Items.Clear();
                kutu.Items.Add("— yok —");
                foreach (Aday aday in DataService.Veri.Adaylar) kutu.Items.Add(aday);
                kutu.SelectedIndex = 0;
                satirlar.Add(new AdaySatiri(kutu, oranlar[i]));
            }
        }

        #endregion

        #region IScenePage

        public void SayfaAcildi()
        {
            Kur();
        }

        /// <summary> Yeni veri geldi: kutular veriden tazelenir. Henuz acilmamis sayfa ilk acilista zaten dolacak. </summary>
        public void VeriYenilendi()
        {
            if (!kuruldu) return;

            Doldur_Click(this, EventArgs.Empty);
        }

        /// <summary> Bu sayfa komut elemek icin durum tutmuyor; yapacak sey yok. </summary>
        public void Sifirla()
        {
        }

        public List<string> VeriKomutlari()
        {
            List<string> komutlar = new List<string>();

            string layer = CommandRepository.Layer;
            int basamak = Ondalik;

            komutlar.Add(VizYazim.Metin(layer, "BASLIK_UST", txt_baslik.Text));
            komutlar.Add(VizYazim.Metin(layer, "sehir_ad", txt_sehir.Text));

            // Acilan sandik ve katilim tam / ayrac / ondalik olarak uce bolunmus,
            // tam ve ondalik parcalar Counter plugin'iyle suruluyor.
            VizYazim.SayacliOran(komutlar, layer, DataService.YuzdeParse(txt_ass.Text),
                "ASS_PUAN1", "TG_NOKTA_SABIT_VAL", "ASS_PUAN2", basamak);

            VizYazim.SayacliOran(komutlar, layer, DataService.YuzdeParse(txt_katilim.Text),
                "KATILIM_ORANI1", "TG_NOKTA_SABIT", "KATILIM_ORANI2", basamak);

            double barMin = CommandRepository.Ayar("BAR_MIN", 0);
            double barMax = CommandRepository.Ayar("BAR_MAX", 100);

            for (int i = 0; i < satirlar.Count; i++)
            {
                int no = i + 1;
                AdaySatiri satir = satirlar[i];

                Aday aday = satir.SeciliAday;
                int oran = DataService.YuzdeParse(satir.Oran.Text);

                komutlar.Add(VizYazim.Metin(layer, "aday" + no + "_isim", aday == null ? "" : aday.Ad));
                komutlar.Add(VizYazim.Metin(layer, "aday" + no + "_oran", "%" + Bicimle(oran, basamak)));
                VizYazim.BarKomutlari(komutlar, layer, "aday_bar" + no, oran, barMin, barMax);

                // Barin rengi: adayin bar gorseli
                if (aday != null)
                {
                    string gorsel = VizYazim.Gorsel(layer, "BAR" + no, aday.VizBarImage);
                    if (gorsel != null) komutlar.Add(gorsel);
                }
            }

            return komutlar;
        }

        #endregion

        #region Veriden doldurma

        private int Ondalik
        {
            get
            {
                int basamak;
                if (cmb_ondalik.SelectedItem == null ||
                    !int.TryParse(cmb_ondalik.SelectedItem.ToString(), out basamak)) return 2;

                return basamak;
            }
        }

        private Secim SeciliSecim
        {
            get { return cmb_secim.SelectedItem as Secim; }
        }

        /// <summary> Secili il ve secim setinden alanlari doldurur. </summary>
        private void VeridenDoldur()
        {
            Secim secim = SeciliSecim;
            Il il = ilSecici1.SeciliIl;

            if (secim == null || il == null) return;

            yukleniyor = true;

            txt_baslik.Text = secim.Ad;
            txt_sehir.Text = il.Ad;

            IlSonucu sonuc = DataService.SonucBul(secim.Kod, il.Plaka);

            if (sonuc == null)
            {
                txt_ass.Text = "";
                txt_katilim.Text = "";

                foreach (AdaySatiri satir in satirlar)
                {
                    satir.Aday.SelectedIndex = 0;
                    satir.Oran.Text = "";
                }

                yukleniyor = false;
                CLog.Error("SONUC BULUNAMADI", secim.Kod + " / plaka " + il.Plaka);
                return;
            }

            int basamak = Ondalik;

            txt_ass.Text = Bicimle(sonuc.AcilanSandik, basamak);
            txt_katilim.Text = Bicimle(sonuc.Katilim, basamak);

            // Slotlar siralamadir: en cok oy alan 1. sirada.
            List<Oy> siralı = new List<Oy>(sonuc.Oylar);
            siralı.Sort(delegate (Oy a, Oy b) { return b.Oran.CompareTo(a.Oran); });

            for (int i = 0; i < satirlar.Count; i++)
            {
                AdaySatiri satir = satirlar[i];

                if (i >= siralı.Count)
                {
                    satir.Aday.SelectedIndex = 0;
                    satir.Oran.Text = "";
                    continue;
                }

                satir.SeciliAday = DataService.AdayBul(siralı[i].Kod);
                satir.Oran.Text = Bicimle(siralı[i].Oran, basamak);
            }

            yukleniyor = false;
        }

        /// <summary> Ondalik hane degisince ekrandaki degerleri yeniden bicimlendirir. </summary>
        private void YenidenBicimle()
        {
            int basamak = Ondalik;

            yukleniyor = true;

            txt_ass.Text = Bicimle(DataService.YuzdeParse(txt_ass.Text), basamak);
            txt_katilim.Text = Bicimle(DataService.YuzdeParse(txt_katilim.Text), basamak);

            foreach (AdaySatiri satir in satirlar)
            {
                if (satir.Oran.Text.Length == 0) continue;
                satir.Oran.Text = Bicimle(DataService.YuzdeParse(satir.Oran.Text), basamak);
            }

            yukleniyor = false;
        }

        #endregion

        #region Olaylar

        private void IlSecici_OnIlSecildi(Il il)
        {
            if (yukleniyor) return;
            VeridenDoldur();
        }

        private void Secim_Degisti(object sender, EventArgs e)
        {
            if (yukleniyor) return;
            VeridenDoldur();
        }

        private void Ondalik_Degisti(object sender, EventArgs e)
        {
            if (yukleniyor) return;
            YenidenBicimle();
        }

        private void Doldur_Click(object sender, EventArgs e)
        {
            VeridenDoldur();
        }

        #endregion

        #region Yardimcilar

        private static string Bicimle(int oranX100, int basamak)
        {
            return VizYazim.Bicimle(oranX100, basamak);
        }

        #endregion

        /// <summary> Bir aday satirindaki kontrolleri bir arada tutar. </summary>
        private class AdaySatiri
        {
            public readonly ComboBox Aday;
            public readonly TextBox Oran;

            public AdaySatiri(ComboBox aday, TextBox oran)
            {
                Aday = aday;
                Oran = oran;
            }

            public Aday SeciliAday
            {
                get { return Aday.SelectedItem as Aday; }
                set
                {
                    if (value == null) { Aday.SelectedIndex = 0; return; }

                    for (int i = 0; i < Aday.Items.Count; i++)
                    {
                        Aday liste = Aday.Items[i] as Aday;
                        if (liste != null && liste.Kod == value.Kod) { Aday.SelectedIndex = i; return; }
                    }

                    Aday.SelectedIndex = 0;
                }
            }
        }
    }
}
