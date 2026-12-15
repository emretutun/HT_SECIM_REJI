using System;
using System.Drawing;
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
                txt_ara.Clear();
                IpucunuKoy();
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

            pnl_sol.Padding = new Padding(8, 0, 8, 6);
            Panel arama = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(4, 15, 4, 8) };
            txt_ara.AccessibleName = "Sahne adı veya numarası";
            txt_ara.Dock = DockStyle.Top;
            txt_ara.BorderStyle = BorderStyle.FixedSingle;
            txt_ara.Font = Tema.Yazi(11F, FontStyle.Regular);
            sahneSayisi.Dock = DockStyle.Right;
            sahneSayisi.Width = 64;
            sahneSayisi.TextAlign = ContentAlignment.TopCenter;
            sahneSayisi.Padding = new Padding(0, 6, 0, 0);
            sahneSayisi.ForeColor = Tema.KartPaneliMetin;
            sahneSayisi.Font = Tema.Yazi(9F, FontStyle.Bold);
            arama.Controls.Add(txt_ara);
            arama.Controls.Add(sahneSayisi);
            pnl_sol.Controls.Add(arama);
            arama.SendToBack();
            pnl_left.Padding = Padding.Empty;
            eslesmeYok.Text = "Eşleşme yok.  Esc ile aramayı temizleyin.";
            eslesmeYok.ForeColor = Color.White;
            eslesmeYok.Font = Tema.Yazi(9F, FontStyle.Regular);
            eslesmeYok.Height = 40;
            eslesmeYok.Visible = false;
            pnl_left.Controls.Add(eslesmeYok);
            sahneSayisi.Text = cards.Count + " / " + cards.Count;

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
            int kart = (sol - 36) / sutun - 8;
            if (sonPanelGenisligi != sol)
            {
                sonPanelGenisligi = sol;
                // Eski sanal genişliği sıfırla. Aksi durumda daraltınca sütunlar sağda kalabilir.
                pnl_left.AutoScroll = false;
                pnl_left.SuspendLayout();
                foreach (SceneCard c in cards) c.KartBoyutu(kart);
                foreach (Label grup in grupBasliklari.Values) grup.Width = sol - 52;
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
