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
        private readonly Panel editor = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Label sahneSayisi = new Label();
        private readonly Label eslesmeYok = new Label();
        private int sonPanelGenisligi;
        private readonly Panel sekmeler = new Panel { Dock = DockStyle.Top };
        private readonly Button aramaTus = new Button();
        private string seciliGrup;

        private void OperatorPaneliniKur()
        {
            Text = "HT SEÇİM   /   Reji";
            SuspendLayout();
            pnl_top.Height = 66;
            pnl_top.Controls.Add(new Label {
                Text = "HT", BackColor = Tema.Yayinda, ForeColor = Color.White,
                Font = Tema.Yazi(16F, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(14, 13, 46, 40)
            });
            pnl_top.Controls.Add(new Label {
                Text = "SEÇİM\nREJİ", ForeColor = Color.White, Font = Tema.Yazi(10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft, Bounds = new Rectangle(67, 10, 62, 46)
            });

            lbl_onair.Font = Tema.Yazi(10F, FontStyle.Bold);
            lbl_onair.AutoEllipsis = true;
            lbl_onair.UseMnemonic = false;
            lbl_head_scene.UseMnemonic = false;
            lbl_onair.Cursor = Cursors.Hand;
            lbl_onair.Click += delegate
            {
                if (onAirCard == null) return;
                GrubuAc(GrupAdi(onAirCard.Scene));
                Card_OnCardClicked(onAirCard);
                pnl_left.ScrollControlIntoView(onAirCard);
            };

            // Engine seçicisinde adres ve port zaten yer alıyor.
            txt_ip.Visible = false;
            cmb_engine.Font = Tema.Yazi(10F, FontStyle.Regular);
            cmb_engine.DropDownWidth = 340;
            btn_connect.Font = lbl_status.Font = lbl_veri.Font = Tema.Yazi(9F, FontStyle.Bold);
            chk_ac.Font = chk_hb.Font = Tema.Yazi(9F, FontStyle.Regular);
            chk_ac.ForeColor = chk_hb.ForeColor = Color.White;
            chk_ac.BackColor = chk_hb.BackColor = Tema.UstSerit;
            chk_ac.Text = "Otomatik bağlan";
            chk_hb.Text = "Nabız kontrolü";
            lbl_veri.AutoEllipsis = true;
            lbl_veri.Cursor = Cursors.Hand;
            lbl_veri.ForeColor = Color.White;

            SahneListesiniKur();
            pnl_head.Height = 72;
            pnl_head.BackColor = Color.White;
            lbl_head_no.Anchor = lbl_head_scene.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_head_no.Font = Tema.Yazi(18F, FontStyle.Bold);
            lbl_head_no.BackColor = Tema.UstSerit;
            lbl_head_scene.Font = Tema.Yazi(11F, FontStyle.Bold);
            lbl_head_scene.BackColor = Color.White;
            lbl_head_scene.ForeColor = Tema.Metin;
            lbl_head_scene.AutoEllipsis = true;
            lbl_head_onair.Font = Tema.Yazi(8.5F, FontStyle.Bold);
            btn_head_hazirla.Font = btn_head_ver.Font = btn_head_al.Font = Tema.Yazi(10F, FontStyle.Bold);
            btn_head_hazirla.Text = "F1   HAZIRLA";
            btn_head_ver.Text = "F2   VER";
            btn_head_al.Text = "F3   AL";
            pnl_page.Controls.Add(editor);
            editor.BackColor = Tema.Panel;
            editor.Resize += delegate { SayfayiSigdir(); };
            SizeChanged += delegate { PaneliSigdir(); };
            ResumeLayout(true);
            PaneliSigdir();
            YayinBilgisi();
        }

        private static string GrupAdi(SceneInfo s)
        {
            return string.IsNullOrWhiteSpace(s.Grup) ? "Diğer" : s.Grup.Trim();
        }

        private void SahneListesiniKur()
        {
            pnl_sol.Padding = new Padding(10, 0, 10, 6);
            pnl_left.Padding = Padding.Empty;
            Panel arama = new Panel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(7, 13, 7, 13) };
            Panel kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.UstSerit, Padding = new Padding(36, 7, 6, 5) };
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
            txt_ara.AccessibleName = "Sahne adı veya numarası";
            txt_ara.Dock = DockStyle.Fill;
            txt_ara.BorderStyle = BorderStyle.None;
            txt_ara.BackColor = kutu.BackColor;
            txt_ara.Font = Tema.Yazi(10.5F, FontStyle.Regular);
            aramaTus.Dock = DockStyle.Right;
            aramaTus.Width = 58;
            aramaTus.Font = Tema.Yazi(8.5F, FontStyle.Bold);
            Tema.Dugme(aramaTus, kutu.BackColor, Tema.KartPaneliMetin);
            aramaTus.Click += delegate {
                if (AramaMetni.Length == 0) txt_ara.Focus();
                else GrubuAc(seciliGrup);
            };
            kutu.Controls.Add(txt_ara);
            kutu.Controls.Add(aramaTus);
            sahneSayisi.Dock = DockStyle.Right;
            sahneSayisi.Width = 74;
            sahneSayisi.TextAlign = ContentAlignment.MiddleRight;
            sahneSayisi.ForeColor = Tema.KartPaneliMetin;
            sahneSayisi.Font = Tema.Yazi(9.5F, FontStyle.Regular);
            arama.Controls.Add(kutu);
            arama.Controls.Add(sahneSayisi);
            pnl_sol.Controls.Add(arama);
            arama.SendToBack();

            // Sıra ve grup adları scenes dosyasından gelir.
            HashSet<string> gruplar = new HashSet<string>();
            foreach (SceneCard kart in cards)
            {
                string ad = GrupAdi(kart.Scene);
                if (gruplar.Add(ad)) SekmeEkle(ad);
            }
            if (gruplar.Count > 1) SekmeEkle(null);
            seciliGrup = cards.Count == 0 ? null : GrupAdi(cards[0].Scene);
            pnl_sol.Controls.Add(sekmeler);
            sekmeler.SendToBack();
            eslesmeYok.Text = "Sahne bulunamadı. Esc ile temizleyin.";
            eslesmeYok.ForeColor = Tema.KartPaneliMetin;
            eslesmeYok.Font = Tema.Yazi(10F, FontStyle.Regular);
            eslesmeYok.Height = 56;
            eslesmeYok.TextAlign = ContentAlignment.MiddleCenter;
            pnl_left.Controls.Add(eslesmeYok);
            KartlariSuz();
        }

        private void SekmeEkle(string grup)
        {
            TextInfo tr = CultureInfo.GetCultureInfo("tr-TR").TextInfo;
            string ad = grup == null ? "Tümü" : tr.ToTitleCase(tr.ToLower(grup)).Replace(" Ve ", " ve ");
            Button b = new Button { Text = ad, Tag = grup, UseMnemonic = false, AutoEllipsis = true,
                Font = Tema.Yazi(10F, FontStyle.Bold), AccessibleName = ad };
            Tema.Dugme(b, Tema.KartPaneli, Tema.KartPaneliMetin);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(43, 68, 94);
            b.Click += delegate { GrubuAc(grup); };
            b.Paint += delegate(object sender, PaintEventArgs e) {
                if (AramaMetni.Length == 0 && (string)b.Tag == seciliGrup)
                    e.Graphics.FillRectangle(Brushes.DeepSkyBlue, 0, b.Height - 3, b.Width, 3);
            };
            headTip.SetToolTip(b, ad);
            sekmeler.Controls.Add(b);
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
            int x = w - 914;
            lbl_onair.SetBounds(138, 13, x - 156, 40);
            cmb_engine.SetBounds(x, 20, 232, 28);
            btn_connect.SetBounds(x + 242, 14, 126, 38);
            chk_ac.Location = new Point(x + 381, 11);
            chk_hb.Location = new Point(x + 381, 35);
            lbl_status.SetBounds(x + 518, 14, 139, 38);
            lbl_veri.SetBounds(x + 668, 14, 231, 38);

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
            int sag = w - sol;
            lbl_head_no.SetBounds(14, 12, 52, 48);
            lbl_head_onair.SetBounds(78, 10, 114, 20);
            lbl_head_scene.SetBounds(76, 31, sag - 482, 30);
            btn_head_hazirla.SetBounds(sag - 390, 13, 134, 46);
            btn_head_ver.SetBounds(sag - 246, 13, 116, 46);
            btn_head_al.SetBounds(sag - 116, 13, 102, 46);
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
