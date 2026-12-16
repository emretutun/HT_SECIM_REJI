namespace HT_SECIM.UI
{
    partial class SceneCard
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.lbl_name = new System.Windows.Forms.Label();
            this.lbl_on = new System.Windows.Forms.Label();
            this.btn_ver = new System.Windows.Forms.Button();
            this.btn_al = new System.Windows.Forms.Button();
            this.pic_thumb = new System.Windows.Forms.PictureBox();
            this.lbl_no = new System.Windows.Forms.Label();
            this.pnl_durum = new System.Windows.Forms.Panel();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.pic_thumb)).BeginInit();
            this.SuspendLayout();
            //
            // lbl_name
            //
            this.lbl_name.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right));
            this.lbl_name.AutoEllipsis = true;
            this.lbl_name.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(57)))), ((int)(((byte)(80)))));
            this.lbl_name.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_name.ForeColor = System.Drawing.Color.White;
            this.lbl_name.Location = new System.Drawing.Point(44, 155);
            this.lbl_name.Name = "lbl_name";
            this.lbl_name.Size = new System.Drawing.Size(166, 48);
            this.lbl_name.TabIndex = 0;
            this.lbl_name.Text = "Sahne adı";
            this.lbl_name.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lbl_name.UseMnemonic = false;
            //
            // lbl_on
            //
            this.lbl_on.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right));
            this.lbl_on.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.lbl_on.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_on.ForeColor = System.Drawing.Color.White;
            this.lbl_on.Location = new System.Drawing.Point(6, 5);
            this.lbl_on.Name = "lbl_on";
            this.lbl_on.Size = new System.Drawing.Size(204, 30);
            this.lbl_on.TabIndex = 1;
            this.lbl_on.Tag = "TEMA_DISI";
            this.lbl_on.Text = "YAYINDA";
            this.lbl_on.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btn_ver
            //
            this.btn_ver.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right));
            this.btn_ver.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(78)))), ((int)(((byte)(90)))));
            this.btn_ver.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btn_ver.FlatAppearance.BorderSize = 0;
            this.btn_ver.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btn_ver.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_ver.ForeColor = System.Drawing.Color.White;
            this.btn_ver.Location = new System.Drawing.Point(212, 162);
            this.btn_ver.Name = "btn_ver";
            this.btn_ver.Size = new System.Drawing.Size(56, 34);
            this.btn_ver.TabIndex = 2;
            this.btn_ver.Tag = "TEMA_DISI";
            this.btn_ver.Text = "VER";
            this.btn_ver.UseVisualStyleBackColor = false;
            //
            // btn_al
            //
            this.btn_al.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right));
            this.btn_al.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(42)))), ((int)(((byte)(64)))));
            this.btn_al.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btn_al.FlatAppearance.BorderSize = 0;
            this.btn_al.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btn_al.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_al.ForeColor = System.Drawing.Color.White;
            this.btn_al.Location = new System.Drawing.Point(214, 5);
            this.btn_al.Name = "btn_al";
            this.btn_al.Size = new System.Drawing.Size(56, 30);
            this.btn_al.TabIndex = 3;
            this.btn_al.Tag = "TEMA_DISI";
            this.btn_al.Text = "AL";
            this.btn_al.UseVisualStyleBackColor = false;
            //
            // pic_thumb
            //
            this.pic_thumb.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right));
            this.pic_thumb.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(28)))), ((int)(((byte)(47)))));
            this.pic_thumb.Location = new System.Drawing.Point(6, 38);
            this.pic_thumb.Name = "pic_thumb";
            this.pic_thumb.Size = new System.Drawing.Size(264, 116);
            this.pic_thumb.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pic_thumb.TabIndex = 4;
            this.pic_thumb.TabStop = false;
            //
            // lbl_no
            //
            this.lbl_no.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left));
            this.lbl_no.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(57)))), ((int)(((byte)(80)))));
            this.lbl_no.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lbl_no.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(177)))), ((int)(((byte)(212)))), ((int)(((byte)(235)))));
            this.lbl_no.Location = new System.Drawing.Point(2, 162);
            this.lbl_no.Name = "lbl_no";
            this.lbl_no.Size = new System.Drawing.Size(42, 34);
            this.lbl_no.TabIndex = 6;
            this.lbl_no.Tag = "TEMA_DISI";
            this.lbl_no.Text = "01";
            this.lbl_no.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // pnl_durum
            //
            this.pnl_durum.Anchor = ((System.Windows.Forms.AnchorStyles)(System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right));
            this.pnl_durum.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(90)))), ((int)(((byte)(134)))));
            this.pnl_durum.Location = new System.Drawing.Point(0, 207);
            this.pnl_durum.Name = "pnl_durum";
            this.pnl_durum.Size = new System.Drawing.Size(276, 3);
            this.pnl_durum.TabIndex = 7;
            this.pnl_durum.Tag = "TEMA_DISI";
            //
            // SceneCard
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(37)))), ((int)(((byte)(57)))), ((int)(((byte)(80)))));
            this.Cursor = System.Windows.Forms.Cursors.Hand;
            this.Margin = new System.Windows.Forms.Padding(7);
            this.Name = "SceneCard";
            this.Size = new System.Drawing.Size(276, 210);
            this.Tag = "TEMA_DISI";
            this.Controls.Add(this.pnl_durum);
            this.Controls.Add(this.lbl_no);
            this.Controls.Add(this.pic_thumb);
            this.Controls.Add(this.btn_al);
            this.Controls.Add(this.btn_ver);
            this.Controls.Add(this.lbl_on);
            this.Controls.Add(this.lbl_name);
            ((System.ComponentModel.ISupportInitialize)(this.pic_thumb)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Label lbl_name;
        private System.Windows.Forms.Label lbl_on;
        private System.Windows.Forms.Button btn_ver;
        private System.Windows.Forms.Button btn_al;
        private System.Windows.Forms.PictureBox pic_thumb;
        private System.Windows.Forms.Label lbl_no;
        private System.Windows.Forms.Panel pnl_durum;
        private System.Windows.Forms.ToolTip toolTip;
    }
}
