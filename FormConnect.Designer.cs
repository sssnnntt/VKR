namespace analyzer
{
    partial class FormConnect
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormConnect));
            label1 = new Label();
            label2 = new Label();
            label3 = new Label();
            label4 = new Label();
            label5 = new Label();
            btnConnect = new Button();
            lblTitle = new Label();
            lblSubtitle = new Label();
            groupConnection = new GroupBox();
            chkSaveConnection = new CheckBox();
            txtPassword = new TextBox();
            cmbDatabase = new ComboBox();
            cmbPort = new ComboBox();
            cmbHost = new ComboBox();
            cmbUser = new ComboBox();
            groupConnection.SuspendLayout();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            label1.ForeColor = Color.FromArgb(55, 65, 81);
            label1.Location = new Point(48, 120);
            label1.Name = "label1";
            label1.Size = new Size(67, 21);
            label1.TabIndex = 0;
            label1.Text = "Сервер";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            label2.ForeColor = Color.FromArgb(55, 65, 81);
            label2.Location = new Point(48, 178);
            label2.Name = "label2";
            label2.Size = new Size(49, 21);
            label2.TabIndex = 1;
            label2.Text = "Порт";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            label3.ForeColor = Color.FromArgb(55, 65, 81);
            label3.Location = new Point(48, 294);
            label3.Name = "label3";
            label3.Size = new Size(116, 21);
            label3.TabIndex = 2;
            label3.Text = "Пользователь";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            label4.ForeColor = Color.FromArgb(55, 65, 81);
            label4.Location = new Point(48, 236);
            label4.Name = "label4";
            label4.Size = new Size(102, 21);
            label4.TabIndex = 3;
            label4.Text = "База данных";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            label5.ForeColor = Color.FromArgb(55, 65, 81);
            label5.Location = new Point(48, 352);
            label5.Name = "label5";
            label5.Size = new Size(67, 21);
            label5.TabIndex = 4;
            label5.Text = "Пароль";
            // 
            // btnConnect
            // 
            btnConnect.BackColor = Color.FromArgb(30, 86, 160);
            btnConnect.FlatAppearance.BorderSize = 0;
            btnConnect.FlatStyle = FlatStyle.Flat;
            btnConnect.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            btnConnect.ForeColor = Color.White;
            btnConnect.Location = new Point(48, 447);
            btnConnect.Name = "btnConnect";
            btnConnect.Size = new Size(404, 42);
            btnConnect.TabIndex = 10;
            btnConnect.Text = "Подключиться";
            btnConnect.UseVisualStyleBackColor = false;
            btnConnect.Click += btnConnect_Click;
            // 
            // lblTitle
            // 
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            lblTitle.ForeColor = Color.FromArgb(30, 64, 120);
            lblTitle.Location = new Point(48, 38);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(409, 41);
            lblTitle.TabIndex = 12;
            lblTitle.Text = "Подключение к PostgreSQL";
            // 
            // lblSubtitle
            // 
            lblSubtitle.AutoSize = true;
            lblSubtitle.Font = new Font("Segoe UI", 10F);
            lblSubtitle.ForeColor = Color.FromArgb(107, 114, 128);
            lblSubtitle.Location = new Point(50, 80);
            lblSubtitle.Name = "lblSubtitle";
            lblSubtitle.Size = new Size(396, 23);
            lblSubtitle.TabIndex = 21;
            lblSubtitle.Text = "Введите параметры подключения к базе данных";
            // 
            // groupConnection
            // 
            groupConnection.Anchor = AnchorStyles.None;
            groupConnection.BackColor = Color.White;
            groupConnection.Controls.Add(lblSubtitle);
            groupConnection.Controls.Add(lblTitle);
            groupConnection.Controls.Add(btnConnect);
            groupConnection.Controls.Add(chkSaveConnection);
            groupConnection.Controls.Add(txtPassword);
            groupConnection.Controls.Add(cmbDatabase);
            groupConnection.Controls.Add(cmbPort);
            groupConnection.Controls.Add(cmbHost);
            groupConnection.Controls.Add(cmbUser);
            groupConnection.Controls.Add(label1);
            groupConnection.Controls.Add(label3);
            groupConnection.Controls.Add(label2);
            groupConnection.Controls.Add(label5);
            groupConnection.Controls.Add(label4);
            groupConnection.FlatStyle = FlatStyle.Flat;
            groupConnection.Location = new Point(241, 24);
            groupConnection.Name = "groupConnection";
            groupConnection.Padding = new Padding(0);
            groupConnection.Size = new Size(500, 505);
            groupConnection.TabIndex = 13;
            groupConnection.TabStop = false;
            // 
            // chkSaveConnection
            // 
            chkSaveConnection.AutoSize = true;
            chkSaveConnection.Font = new Font("Segoe UI", 9.5F);
            chkSaveConnection.ForeColor = Color.FromArgb(55, 65, 81);
            chkSaveConnection.Location = new Point(48, 404);
            chkSaveConnection.Name = "chkSaveConnection";
            chkSaveConnection.Size = new Size(268, 25);
            chkSaveConnection.TabIndex = 17;
            chkSaveConnection.Text = "Сохранять данные подключения";
            chkSaveConnection.UseVisualStyleBackColor = true;
            // 
            // txtPassword
            // 
            txtPassword.BackColor = Color.FromArgb(248, 250, 252);
            txtPassword.BorderStyle = BorderStyle.FixedSingle;
            txtPassword.Font = new Font("Segoe UI", 10F);
            txtPassword.Location = new Point(176, 349);
            txtPassword.Name = "txtPassword";
            txtPassword.Size = new Size(276, 30);
            txtPassword.TabIndex = 20;
            txtPassword.UseSystemPasswordChar = true;
            // 
            // cmbDatabase
            // 
            cmbDatabase.BackColor = Color.FromArgb(248, 250, 252);
            cmbDatabase.FlatStyle = FlatStyle.Flat;
            cmbDatabase.Font = new Font("Segoe UI", 10F);
            cmbDatabase.FormattingEnabled = true;
            cmbDatabase.Location = new Point(176, 233);
            cmbDatabase.Name = "cmbDatabase";
            cmbDatabase.Size = new Size(276, 31);
            cmbDatabase.TabIndex = 19;
            // 
            // cmbPort
            // 
            cmbPort.BackColor = Color.FromArgb(248, 250, 252);
            cmbPort.FlatStyle = FlatStyle.Flat;
            cmbPort.Font = new Font("Segoe UI", 10F);
            cmbPort.FormattingEnabled = true;
            cmbPort.Location = new Point(176, 175);
            cmbPort.Name = "cmbPort";
            cmbPort.Size = new Size(276, 31);
            cmbPort.TabIndex = 18;
            // 
            // cmbHost
            // 
            cmbHost.BackColor = Color.FromArgb(248, 250, 252);
            cmbHost.FlatStyle = FlatStyle.Flat;
            cmbHost.Font = new Font("Segoe UI", 10F);
            cmbHost.FormattingEnabled = true;
            cmbHost.Location = new Point(176, 117);
            cmbHost.Name = "cmbHost";
            cmbHost.Size = new Size(276, 31);
            cmbHost.TabIndex = 17;
            // 
            // cmbUser
            // 
            cmbUser.BackColor = Color.FromArgb(248, 250, 252);
            cmbUser.FlatStyle = FlatStyle.Flat;
            cmbUser.Font = new Font("Segoe UI", 10F);
            cmbUser.FormattingEnabled = true;
            cmbUser.Location = new Point(176, 291);
            cmbUser.Name = "cmbUser";
            cmbUser.Size = new Size(276, 31);
            cmbUser.TabIndex = 16;
            // 
            // FormConnect
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(245, 247, 250);
            ClientSize = new Size(982, 553);
            Controls.Add(groupConnection);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MinimumSize = new Size(900, 550);
            Name = "FormConnect";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Анализатор схем PostgreSQL";
            groupConnection.ResumeLayout(false);
            groupConnection.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;
        private Label label5;
        private Button btnConnect;
        private Label lblTitle;
        private GroupBox groupConnection;
        private ComboBox cmbUser;
        private CheckBox chkSaveConnection;
        private ComboBox cmbDatabase;
        private ComboBox cmbPort;
        private ComboBox cmbHost;
        private TextBox txtPassword;
        private Label lblSubtitle;
    }
}
