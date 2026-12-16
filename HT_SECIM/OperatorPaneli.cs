using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using HT_SECIM.Core;
using HT_SECIM.UI;

namespace HT_SECIM
{
    public partial class Form1
    {
        private int sonPanelGenisligi;
        private string seciliGrup;

        private void OperatorPaneliniKur()
        {
            lbl_onair.Click += delegate
            {
                if (onAirCard == null) return;
                GrubuAc(GrupAdi(onAirCard.Scene));
                Card_OnCardClicked(onAirCard);
                pnl_left.ScrollControlIntoView(onAirCard);
            };

            SahneListesiniKur();
            editor.Resize += delegate { SayfayiSigdir(); };
            SizeChanged += delegate { PaneliSigdir(); };
            PaneliSigdir();
            YayinBilgisi();
        }

        private static string GrupAdi(SceneInfo s)
        {
            return string.IsNullOrWhiteSpace(s.Grup) ? "Diğer" : s.Grup.Trim();
        }

        private void SahneListesiniKur()
        {
            kutu.Paint += delegate(object sender, PaintEventArgs e)
            {
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (Pen kalem = new Pen(Tema.KartPaneliMetin, 1.7F))
                {
                    e.Graphics.DrawEllipse(kalem, 12, 10, 11, 11);
                    e.Graphics.DrawLine(kalem, 22, 20, 27, 25);
                }
                if (txt_ara.Focused) e.Graphics.DrawLine(Pens.DeepSkyBlue, 0, kutu.Height - 1, kutu.Width, kutu.Height - 1);
            };
            kutu.Click += delegate { txt_ara.Focus(); };
            txt_ara.GotFocus += delegate { kutu.Invalidate(); };
            txt_ara.LostFocus += delegate { kutu.Invalidate(); };
            aramaTus.Click += delegate {
                if (AramaMetni.Length == 0) txt_ara.Focus();
                else GrubuAc(seciliGrup);
            };
            // Sıra ve grup adları scenes dosyasından gelir.
            HashSet<string> gruplar = new HashSet<string>();
            foreach (SceneCard kart in cards)
            {
                string ad = GrupAdi(kart.Scene);
                if (gruplar.Add(ad)) SekmeEkle(ad);
            }
            if (gruplar.Count > 1) SekmeEkle(null);
            seciliGrup = cards.Count == 0 ? null : GrupAdi(cards[0].Scene);
            while (sekmeler.Controls.Count > sekmeSayisi)
                sekmeler.Controls[sekmeler.Controls.Count - 1].Dispose();
            KartlariSuz();
        }

        private int sekmeSayisi;

        private void SekmeEkle(string grup)
        {
            TextInfo tr = CultureInfo.GetCultureInfo("tr-TR").TextInfo;
            string ad = grup == null ? "Tümü" : tr.ToTitleCase(tr.ToLower(grup)).Replace(" Ve ", " ve ");
            Button b;
            if (sekmeSayisi < sekmeler.Controls.Count)
                b = (Button)sekmeler.Controls[sekmeSayisi];
            else
            {
                // Yalnızca scenes dosyasına fazladan grup eklenmişse yeni bir sekme gerekir.
                b = new Button { UseMnemonic = false, AutoEllipsis = true, Font = btn_barGrafik.Font };
                Tema.Dugme(b, Tema.KartPaneli, Tema.KartPaneliMetin);
                b.FlatAppearance.MouseOverBackColor = btn_barGrafik.FlatAppearance.MouseOverBackColor;
                sekmeler.Controls.Add(b);
            }
            sekmeSayisi++;
            b.Text = b.AccessibleName = ad;
            b.Tag = grup;
            b.Click += delegate { GrubuAc(grup); };
            b.Paint += delegate(object sender, PaintEventArgs e) {
                if (AramaMetni.Length == 0 && (string)b.Tag == seciliGrup)
                    e.Graphics.FillRectangle(Brushes.DeepSkyBlue, 0, b.Height - 3, b.Width, 3);
            };
            headTip.SetToolTip(b, ad);
        }

        private void GrubuAc(string grup)
        {
            seciliGrup = grup;
            if (AramaMetni.Length == 0) KartlariSuz();
            else
            {
                // TextChanged yeni sekmeyi filtreler.
                txt_ara.ForeColor = txt_ara.Focused ? Color.White : Tema.KartPaneliMetin;
                txt_ara.Text = txt_ara.Focused ? "" : ARAMA_IPUCU;
            }
        }

        private void SekmeleriBoya(bool araniyor)
        {
            aramaTus.Text = araniyor ? "Temizle" : "Ctrl+F";
            foreach (Button b in sekmeler.Controls)
            {
                bool aktif = !araniyor && (string)b.Tag == seciliGrup;
                b.BackColor = aktif ? Color.FromArgb(36, 68, 97) : Tema.KartPaneli;
                b.ForeColor = aktif ? Color.White : Tema.KartPaneliMetin;
                b.Invalidate();
            }
        }

        private void SekmeleriSigdir(int genislik)
        {
            sahneSayisi.Visible = genislik >= 350;
            int adet = sekmeler.Controls.Count;
            if (adet == 0) return;
            int sutun = Math.Min(adet, Math.Max(2, genislik / 144));
            if (adet == 4 && sutun == 3) sutun = 2;
            int h = genislik < 540 ? 41 : 48;
            sekmeler.Height = 10 + ((adet + sutun - 1) / sutun) * h;
            for (int i = 0; i < adet; i++)
            {
                int x = (genislik - 14) * (i % sutun) / sutun;
                int son = (genislik - 14) * (i % sutun + 1) / sutun;
                sekmeler.Controls[i].SetBounds(7 + x, 10 + i / sutun * h, son - x, h);
            }
        }

        private void PaneliSigdir()
        {
            if (WindowState == FormWindowState.Minimized || ClientSize.Width < 900) return;
            int w = ClientSize.Width;
            int sol = Math.Max(280, Math.Min(950, w - 990));
            int sutun = sol >= 730 ? 3 : sol >= 450 ? 2 : 1;
            sol = Math.Min(sol, sutun * 318 + 40);
            pnl_sol.Width = sol;
            int kart = (sol - 40) / sutun - 14;
            if (sonPanelGenisligi != sol)
            {
                sonPanelGenisligi = sol;
                // Eski sanal genişliği sıfırla. Aksi durumda daraltınca sütunlar sağda kalabilir.
                pnl_left.AutoScroll = false;
                pnl_left.SuspendLayout();
                foreach (SceneCard c in cards) c.KartBoyutu(kart);
                SekmeleriSigdir(sol - pnl_sol.Padding.Horizontal);
                eslesmeYok.Width = sol - 52;
                pnl_left.ResumeLayout(true);
                pnl_left.AutoScroll = true;
            }
            SayfayiSigdir();
            editor.PerformLayout();
        }

        private void SayfayiSigdir()
        {
            if (selectedCard == null) return;
            UserControl sayfa;
            if (!pages.TryGetValue(selectedCard.Scene.No, out sayfa) || sayfa == null) return;
            // Küçük ekranlarda sabit konumlu alanlar kesilmesin.
            sayfa.Size = new Size(Math.Max(960, editor.ClientSize.Width - 16),
                                  Math.Max(510, editor.ClientSize.Height - 16));
        }

        private void YayinBilgisi()
        {
            lbl_onair.Text = onAirCard == null ? "YAYINDA SAHNE YOK" :
                "YAYINDA    " + onAirCard.Scene.No.ToString("00") + "   " + onAirCard.Scene.Name;
            lbl_onair.BackColor = onAirCard == null ? Tema.Bos : Tema.Yayinda;
            headTip.SetToolTip(lbl_onair, onAirCard == null ? "" : lbl_onair.Text + "\nSahneye dönmek için tıklayın");
            foreach (SceneCard kart in cards) kart.VeriyiKontrolEt(VeriVar);
        }
    }
}
