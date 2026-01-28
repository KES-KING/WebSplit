namespace WebSplit
{
    partial class MainForm
    {
        /// <summary>
        ///Gerekli tasarımcı değişkeni.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///Kullanılan tüm kaynakları temizleyin.
        /// </summary>
        ///<param name="disposing">yönetilen kaynaklar dispose edilmeliyse doğru; aksi halde yanlış.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer üretilen kod

        /// <summary>
        /// Tasarımcı desteği için gerekli metot - bu metodun 
        ///içeriğini kod düzenleyici ile değiştirmeyin.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.dosyaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.ayarlarToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.yardimToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.kullanimToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.hakkindaToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.tamEkranToolStripButton = new System.Windows.Forms.ToolStripButton();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.webBrowser4 = new Microsoft.Web.WebView2.WinForms.WebView2();
            this.webBrowser3 = new Microsoft.Web.WebView2.WinForms.WebView2();
            this.webBrowser2 = new Microsoft.Web.WebView2.WinForms.WebView2();
            this.webBrowser1 = new Microsoft.Web.WebView2.WinForms.WebView2();
            this.menuStrip1.SuspendLayout();
            this.tableLayoutPanel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser4)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser3)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser2)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser1)).BeginInit();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.dosyaToolStripMenuItem,
            this.yardimToolStripMenuItem,
            this.tamEkranToolStripButton});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(834, 26);
            this.menuStrip1.TabIndex = 1;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // dosyaToolStripMenuItem
            // 
            this.dosyaToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.ayarlarToolStripMenuItem});
            this.dosyaToolStripMenuItem.Name = "dosyaToolStripMenuItem";
            this.dosyaToolStripMenuItem.Size = new System.Drawing.Size(51, 22);
            this.dosyaToolStripMenuItem.Text = "Dosya";
            // 
            // ayarlarToolStripMenuItem
            // 
            this.ayarlarToolStripMenuItem.Image = global::WebSplit.Properties.Resources.settingsicon;
            this.ayarlarToolStripMenuItem.Name = "ayarlarToolStripMenuItem";
            this.ayarlarToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.ayarlarToolStripMenuItem.Text = "Ayarlar...";
            this.ayarlarToolStripMenuItem.Click += new System.EventHandler(this.ayarlarToolStripMenuItem_Click);
            // 
            // yardimToolStripMenuItem
            // 
            this.yardimToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.kullanimToolStripMenuItem,
            this.hakkindaToolStripMenuItem});
            this.yardimToolStripMenuItem.Name = "yardimToolStripMenuItem";
            this.yardimToolStripMenuItem.Size = new System.Drawing.Size(56, 22);
            this.yardimToolStripMenuItem.Text = "Yardım";
            // 
            // kullanimToolStripMenuItem
            // 
            this.kullanimToolStripMenuItem.Name = "kullanimToolStripMenuItem";
            this.kullanimToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.kullanimToolStripMenuItem.Text = "Kullanım...";
            this.kullanimToolStripMenuItem.Click += new System.EventHandler(this.kullanimToolStripMenuItem_Click);
            // 
            // hakkindaToolStripMenuItem
            // 
            this.hakkindaToolStripMenuItem.Name = "hakkindaToolStripMenuItem";
            this.hakkindaToolStripMenuItem.Size = new System.Drawing.Size(180, 22);
            this.hakkindaToolStripMenuItem.Text = "Hakkında...";
            this.hakkindaToolStripMenuItem.Click += new System.EventHandler(this.hakkindaToolStripMenuItem_Click);
            // 
            // tamEkranToolStripButton
            // 
            this.tamEkranToolStripButton.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.tamEkranToolStripButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.tamEkranToolStripButton.Name = "tamEkranToolStripButton";
            this.tamEkranToolStripButton.Size = new System.Drawing.Size(65, 19);
            this.tamEkranToolStripButton.Text = "Tam Ekran";
            this.tamEkranToolStripButton.Click += new System.EventHandler(this.tamEkranToolStripButton_Click);
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.Controls.Add(this.webBrowser4, 1, 1);
            this.tableLayoutPanel1.Controls.Add(this.webBrowser3, 0, 1);
            this.tableLayoutPanel1.Controls.Add(this.webBrowser2, 1, 0);
            this.tableLayoutPanel1.Controls.Add(this.webBrowser1, 0, 0);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 26);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 2;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(834, 785);
            this.tableLayoutPanel1.TabIndex = 0;
            // 
            // webBrowser4
            // 
            this.webBrowser4.AllowExternalDrop = true;
            this.webBrowser4.CreationProperties = null;
            this.webBrowser4.DefaultBackgroundColor = System.Drawing.Color.White;
            this.webBrowser4.Dock = System.Windows.Forms.DockStyle.Fill;
            this.webBrowser4.ForeColor = System.Drawing.Color.White;
            this.webBrowser4.Location = new System.Drawing.Point(420, 395);
            this.webBrowser4.Name = "webBrowser4";
            this.webBrowser4.Size = new System.Drawing.Size(411, 387);
            this.webBrowser4.TabIndex = 3;
            this.webBrowser4.ZoomFactor = 1D;
            // 
            // webBrowser3
            // 
            this.webBrowser3.AllowExternalDrop = true;
            this.webBrowser3.CreationProperties = null;
            this.webBrowser3.DefaultBackgroundColor = System.Drawing.Color.White;
            this.webBrowser3.Dock = System.Windows.Forms.DockStyle.Fill;
            this.webBrowser3.ForeColor = System.Drawing.Color.White;
            this.webBrowser3.Location = new System.Drawing.Point(3, 395);
            this.webBrowser3.Name = "webBrowser3";
            this.webBrowser3.Size = new System.Drawing.Size(411, 387);
            this.webBrowser3.TabIndex = 2;
            this.webBrowser3.ZoomFactor = 1D;
            // 
            // webBrowser2
            // 
            this.webBrowser2.AllowExternalDrop = true;
            this.webBrowser2.CreationProperties = null;
            this.webBrowser2.DefaultBackgroundColor = System.Drawing.Color.White;
            this.webBrowser2.Dock = System.Windows.Forms.DockStyle.Fill;
            this.webBrowser2.ForeColor = System.Drawing.Color.White;
            this.webBrowser2.Location = new System.Drawing.Point(420, 3);
            this.webBrowser2.Name = "webBrowser2";
            this.webBrowser2.Size = new System.Drawing.Size(411, 386);
            this.webBrowser2.TabIndex = 1;
            this.webBrowser2.ZoomFactor = 1D;
            // 
            // webBrowser1
            // 
            this.webBrowser1.AllowExternalDrop = true;
            this.webBrowser1.CreationProperties = null;
            this.webBrowser1.DefaultBackgroundColor = System.Drawing.Color.White;
            this.webBrowser1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.webBrowser1.ForeColor = System.Drawing.Color.White;
            this.webBrowser1.Location = new System.Drawing.Point(3, 3);
            this.webBrowser1.Name = "webBrowser1";
            this.webBrowser1.Size = new System.Drawing.Size(411, 386);
            this.webBrowser1.TabIndex = 0;
            this.webBrowser1.ZoomFactor = 1D;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Black;
            this.ClientSize = new System.Drawing.Size(834, 811);
            this.Controls.Add(this.tableLayoutPanel1);
            this.Controls.Add(this.menuStrip1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.KeyPreview = true;
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "MainForm";
            this.Text = "WebSplit";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.MainForm_KeyDown);
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            this.tableLayoutPanel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser4)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser3)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser2)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.webBrowser1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private Microsoft.Web.WebView2.WinForms.WebView2 webBrowser4;
        private Microsoft.Web.WebView2.WinForms.WebView2 webBrowser3;
        private Microsoft.Web.WebView2.WinForms.WebView2 webBrowser2;
        private Microsoft.Web.WebView2.WinForms.WebView2 webBrowser1;
        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem dosyaToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem ayarlarToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem yardimToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem kullanimToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem hakkindaToolStripMenuItem;
        private System.Windows.Forms.ToolStripButton tamEkranToolStripButton;
    }
}

