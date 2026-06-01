namespace analyzer
{
    partial class FormAnalyze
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormAnalyze));
            panelTop = new Panel();
            lblRiskScore = new Label();
            btnAnalyze = new Button();
            lblRiskLevel = new Label();
            btnBack = new Button();
            lblConnectionInfo = new Label();
            splitContainerMain = new SplitContainer();
            treeDatabase = new TreeView();
            splitContainerContent = new SplitContainer();
            panelDetails = new Panel();
            panelSummaryCard = new Panel();
            picWelcomeShield = new PictureBox();
            txtSummary = new RichTextBox();
            panelTable = new Panel();
            dgvChecks = new DataGridView();
            panelCardsContainer = new Panel();
            panelCardsViewport = new Panel();
            flowRiskCards = new FlowLayoutPanel();
            btnCardsRight = new Button();
            btnCardsLeft = new Button();
            lblDetailsTitle = new Label();
            panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainerMain).BeginInit();
            splitContainerMain.Panel1.SuspendLayout();
            splitContainerMain.Panel2.SuspendLayout();
            splitContainerMain.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitContainerContent).BeginInit();
            splitContainerContent.Panel1.SuspendLayout();
            splitContainerContent.Panel2.SuspendLayout();
            splitContainerContent.SuspendLayout();
            panelDetails.SuspendLayout();
            panelSummaryCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picWelcomeShield).BeginInit();
            panelTable.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvChecks).BeginInit();
            panelCardsContainer.SuspendLayout();
            panelCardsViewport.SuspendLayout();
            SuspendLayout();
            // 
            // panelTop
            // 
            panelTop.BackColor = Color.FromArgb(30, 86, 160);
            panelTop.Controls.Add(lblRiskScore);
            panelTop.Controls.Add(btnAnalyze);
            panelTop.Controls.Add(lblRiskLevel);
            panelTop.Controls.Add(btnBack);
            panelTop.Controls.Add(lblConnectionInfo);
            panelTop.Dock = DockStyle.Top;
            panelTop.ForeColor = SystemColors.Window;
            panelTop.Location = new Point(0, 0);
            panelTop.Name = "panelTop";
            panelTop.Padding = new Padding(22, 14, 22, 14);
            panelTop.Size = new Size(1082, 96);
            panelTop.TabIndex = 0;
            // 
            // lblRiskScore
            // 
            lblRiskScore.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblRiskScore.AutoSize = true;
            lblRiskScore.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            lblRiskScore.Location = new Point(814, 57);
            lblRiskScore.Name = "lblRiskScore";
            lblRiskScore.Size = new Size(66, 23);
            lblRiskScore.TabIndex = 4;
            lblRiskScore.Text = "Баллы:";
            // 
            // btnAnalyze
            // 
            btnAnalyze.BackColor = Color.FromArgb(25, 118, 210);
            btnAnalyze.FlatAppearance.BorderSize = 0;
            btnAnalyze.FlatStyle = FlatStyle.Flat;
            btnAnalyze.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnAnalyze.Location = new Point(122, 30);
            btnAnalyze.Name = "btnAnalyze";
            btnAnalyze.Size = new Size(118, 38);
            btnAnalyze.TabIndex = 2;
            btnAnalyze.Text = "Анализ";
            btnAnalyze.UseVisualStyleBackColor = false;
            btnAnalyze.Click += btnAnalyze_Click;
            // 
            // lblRiskLevel
            // 
            lblRiskLevel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblRiskLevel.AutoSize = true;
            lblRiskLevel.Font = new Font("Segoe UI Semibold", 15F, FontStyle.Bold);
            lblRiskLevel.Location = new Point(812, 20);
            lblRiskLevel.Name = "lblRiskLevel";
            lblRiskLevel.Size = new Size(77, 35);
            lblRiskLevel.TabIndex = 3;
            lblRiskLevel.Text = "Риск:";
            // 
            // btnBack
            // 
            btnBack.BackColor = Color.FromArgb(49, 92, 155);
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.FlatStyle = FlatStyle.Flat;
            btnBack.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnBack.Location = new Point(22, 30);
            btnBack.Name = "btnBack";
            btnBack.Size = new Size(88, 38);
            btnBack.TabIndex = 1;
            btnBack.Text = "Назад";
            btnBack.UseVisualStyleBackColor = false;
            btnBack.Click += btnBack_Click;
            // 
            // lblConnectionInfo
            // 
            lblConnectionInfo.AutoSize = true;
            lblConnectionInfo.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblConnectionInfo.Location = new Point(264, 35);
            lblConnectionInfo.Name = "lblConnectionInfo";
            lblConnectionInfo.Size = new Size(213, 25);
            lblConnectionInfo.TabIndex = 0;
            lblConnectionInfo.Text = "База:  | Пользователь: ";
            // 
            // splitContainerMain
            // 
            splitContainerMain.Dock = DockStyle.Fill;
            splitContainerMain.FixedPanel = FixedPanel.Panel1;
            splitContainerMain.Location = new Point(0, 96);
            splitContainerMain.Name = "splitContainerMain";
            // 
            // splitContainerMain.Panel1
            // 
            splitContainerMain.Panel1.Controls.Add(treeDatabase);
            // 
            // splitContainerMain.Panel2
            // 
            splitContainerMain.Panel2.Controls.Add(splitContainerContent);
            splitContainerMain.Panel2.Controls.Add(panelCardsContainer);
            splitContainerMain.Size = new Size(1082, 507);
            splitContainerMain.SplitterDistance = 252;
            splitContainerMain.TabIndex = 1;
            // 
            // splitContainerContent
            // 
            splitContainerContent.Dock = DockStyle.Fill;
            splitContainerContent.Location = new Point(0, 0);
            splitContainerContent.Name = "splitContainerContent";
            splitContainerContent.Orientation = Orientation.Horizontal;
            // 
            // splitContainerContent.Panel1
            // 
            splitContainerContent.Panel1.Controls.Add(panelTable);
            // 
            // splitContainerContent.Panel2
            // 
            splitContainerContent.Panel2.Controls.Add(panelDetails);
            splitContainerContent.Size = new Size(826, 507);
            splitContainerContent.SplitterDistance = 246;
            splitContainerContent.TabIndex = 3;
            // 
            // treeDatabase
            // 
            treeDatabase.BackColor = Color.White;
            treeDatabase.BorderStyle = BorderStyle.None;
            treeDatabase.Dock = DockStyle.Fill;
            treeDatabase.Font = new Font("Segoe UI", 10F);
            treeDatabase.Location = new Point(0, 0);
            treeDatabase.Name = "treeDatabase";
            treeDatabase.Size = new Size(252, 507);
            treeDatabase.TabIndex = 0;
            // 
            // panelDetails
            // 
            panelDetails.BackColor = Color.FromArgb(245, 247, 250);
            panelDetails.Controls.Add(panelSummaryCard);
            panelDetails.Dock = DockStyle.Fill;
            panelDetails.Location = new Point(0, 0);
            panelDetails.Name = "panelDetails";
            panelDetails.Padding = new Padding(14, 12, 14, 14);
            panelDetails.Size = new Size(826, 257);
            panelDetails.TabIndex = 0;
            // 
            // panelSummaryCard
            // 
            panelSummaryCard.BackColor = Color.White;
            panelSummaryCard.Controls.Add(picWelcomeShield);
            panelSummaryCard.Controls.Add(txtSummary);
            panelSummaryCard.Dock = DockStyle.Fill;
            panelSummaryCard.Location = new Point(14, 12);
            panelSummaryCard.Name = "panelSummaryCard";
            panelSummaryCard.Padding = new Padding(18, 16, 18, 16);
            panelSummaryCard.Size = new Size(798, 231);
            panelSummaryCard.TabIndex = 1;
            // 
            // picWelcomeShield
            // 
            picWelcomeShield.BackColor = Color.White;
            picWelcomeShield.Location = new Point(363, 32);
            picWelcomeShield.Name = "picWelcomeShield";
            picWelcomeShield.Size = new Size(72, 72);
            picWelcomeShield.SizeMode = PictureBoxSizeMode.Zoom;
            picWelcomeShield.TabIndex = 1;
            picWelcomeShield.TabStop = false;
            picWelcomeShield.Visible = false;
            // 
            // txtSummary
            // 
            txtSummary.BackColor = Color.FromArgb(252, 253, 255);
            txtSummary.BorderStyle = BorderStyle.None;
            txtSummary.Dock = DockStyle.Fill;
            txtSummary.Font = new Font("Segoe UI", 10F);
            txtSummary.Location = new Point(18, 16);
            txtSummary.Name = "txtSummary";
            txtSummary.ReadOnly = true;
            txtSummary.ScrollBars = RichTextBoxScrollBars.Vertical;
            txtSummary.Size = new Size(762, 199);
            txtSummary.TabIndex = 0;
            txtSummary.TabStop = false;
            txtSummary.Text = "";
            // 
            // panelTable
            // 
            panelTable.BackColor = Color.FromArgb(245, 247, 250);
            panelTable.Controls.Add(dgvChecks);
            panelTable.Dock = DockStyle.Fill;
            panelTable.Location = new Point(0, 0);
            panelTable.Name = "panelTable";
            panelTable.Padding = new Padding(14, 8, 14, 8);
            panelTable.Size = new Size(826, 246);
            panelTable.TabIndex = 1;
            // 
            // dgvChecks
            // 
            dgvChecks.AllowUserToAddRows = false;
            dgvChecks.AllowUserToDeleteRows = false;
            dgvChecks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvChecks.BackgroundColor = Color.White;
            dgvChecks.BorderStyle = BorderStyle.None;
            dgvChecks.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvChecks.Dock = DockStyle.Fill;
            dgvChecks.EnableHeadersVisualStyles = false;
            dgvChecks.Location = new Point(14, 8);
            dgvChecks.Name = "dgvChecks";
            dgvChecks.ReadOnly = true;
            dgvChecks.RowHeadersVisible = false;
            dgvChecks.RowHeadersWidth = 51;
            dgvChecks.Size = new Size(798, 230);
            dgvChecks.TabIndex = 0;
            // 
            // panelCardsContainer
            // 
            panelCardsContainer.BackColor = Color.FromArgb(245, 247, 250);
            panelCardsContainer.Controls.Add(panelCardsViewport);
            panelCardsContainer.Controls.Add(btnCardsRight);
            panelCardsContainer.Controls.Add(btnCardsLeft);
            panelCardsContainer.Dock = DockStyle.Top;
            panelCardsContainer.Location = new Point(0, 0);
            panelCardsContainer.Name = "panelCardsContainer";
            panelCardsContainer.Padding = new Padding(14, 8, 14, 10);
            panelCardsContainer.Size = new Size(826, 158);
            panelCardsContainer.TabIndex = 2;
            panelCardsContainer.Visible = false;
            // 
            // panelCardsViewport
            // 
            panelCardsViewport.BackColor = Color.FromArgb(245, 247, 250);
            panelCardsViewport.Controls.Add(flowRiskCards);
            panelCardsViewport.Dock = DockStyle.Fill;
            panelCardsViewport.Location = new Point(48, 8);
            panelCardsViewport.Name = "panelCardsViewport";
            panelCardsViewport.Size = new Size(730, 140);
            panelCardsViewport.TabIndex = 3;
            // 
            // flowRiskCards
            // 
            flowRiskCards.BackColor = Color.FromArgb(245, 247, 250);
            flowRiskCards.Location = new Point(0, 0);
            flowRiskCards.Name = "flowRiskCards";
            flowRiskCards.Size = new Size(730, 140);
            flowRiskCards.TabIndex = 0;
            flowRiskCards.WrapContents = false;
            // 
            // btnCardsRight
            // 
            btnCardsRight.BackColor = Color.FromArgb(245, 247, 250);
            btnCardsRight.Dock = DockStyle.Right;
            btnCardsRight.FlatAppearance.BorderSize = 0;
            btnCardsRight.FlatStyle = FlatStyle.Flat;
            btnCardsRight.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            btnCardsRight.ForeColor = Color.FromArgb(71, 85, 105);
            btnCardsRight.Location = new Point(778, 8);
            btnCardsRight.Name = "btnCardsRight";
            btnCardsRight.Size = new Size(34, 140);
            btnCardsRight.TabIndex = 2;
            btnCardsRight.Text = "›";
            btnCardsRight.UseVisualStyleBackColor = false;
            btnCardsRight.Click += btnCardsRight_Click;
            // 
            // btnCardsLeft
            // 
            btnCardsLeft.BackColor = Color.FromArgb(245, 247, 250);
            btnCardsLeft.Dock = DockStyle.Left;
            btnCardsLeft.FlatAppearance.BorderSize = 0;
            btnCardsLeft.FlatStyle = FlatStyle.Flat;
            btnCardsLeft.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            btnCardsLeft.ForeColor = Color.FromArgb(71, 85, 105);
            btnCardsLeft.Location = new Point(14, 8);
            btnCardsLeft.Name = "btnCardsLeft";
            btnCardsLeft.Size = new Size(34, 140);
            btnCardsLeft.TabIndex = 1;
            btnCardsLeft.Text = "‹";
            btnCardsLeft.UseVisualStyleBackColor = false;
            btnCardsLeft.Click += btnCardsLeft_Click;
            // 
            // lblDetailsTitle
            // 
            lblDetailsTitle.Dock = DockStyle.Top;
            lblDetailsTitle.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            lblDetailsTitle.ForeColor = Color.FromArgb(30, 64, 120);
            lblDetailsTitle.Location = new Point(18, 14);
            lblDetailsTitle.Name = "lblDetailsTitle";
            lblDetailsTitle.Size = new Size(762, 28);
            lblDetailsTitle.TabIndex = 1;
            lblDetailsTitle.Text = "Подробности";
            lblDetailsTitle.TextAlign = ContentAlignment.MiddleLeft;
            lblDetailsTitle.Visible = false;
            // 
            // FormAnalyze
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.WhiteSmoke;
            ClientSize = new Size(1082, 603);
            Controls.Add(splitContainerMain);
            Controls.Add(panelTop);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MinimumSize = new Size(1100, 650);
            Name = "FormAnalyze";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Анализатор схем PostgreSQL";
            WindowState = FormWindowState.Maximized;
            panelTop.ResumeLayout(false);
            panelTop.PerformLayout();
            splitContainerMain.Panel1.ResumeLayout(false);
            splitContainerMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainerMain).EndInit();
            splitContainerMain.ResumeLayout(false);
            splitContainerContent.Panel1.ResumeLayout(false);
            splitContainerContent.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainerContent).EndInit();
            splitContainerContent.ResumeLayout(false);
            panelDetails.ResumeLayout(false);
            panelSummaryCard.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)picWelcomeShield).EndInit();
            panelTable.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvChecks).EndInit();
            panelCardsContainer.ResumeLayout(false);
            panelCardsViewport.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Panel panelTop;
        private Label lblConnectionInfo;
        private Button btnAnalyze;
        private Button btnBack;
        private SplitContainer splitContainerMain;
        private SplitContainer splitContainerContent;
        private TreeView treeDatabase;
        private DataGridView dgvChecks;
        private Label lblRiskLevel;
        private Label lblRiskScore;
        private FlowLayoutPanel flowRiskCards;
        private RichTextBox txtSummary;
        private Panel panelDetails;
        private Panel panelSummaryCard;
        private PictureBox picWelcomeShield;
        private Label lblDetailsTitle;
        private Panel panelTable;
        private Panel panelCardsContainer;
        private Button btnCardsLeft;
        private Button btnCardsRight;
        private Panel panelCardsViewport;
    }
}
