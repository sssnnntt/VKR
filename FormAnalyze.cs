using Microsoft.VisualBasic.ApplicationServices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Npgsql;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace analyzer
{
    public partial class FormAnalyze : Form
    {
        private string _connectionString;
        private string _database;
        private string _user;
        private DatabaseService _databaseService;
        private bool _isBackButtonClicked = false;
        private bool _isInitialSummaryVisible = false;
        private List<AnalysisResult> _lastResults = new List<AnalysisResult>();
        private int _analyzedSchemaCount = 0;
        private int _summaryLinkStart = -1;
        private int _summaryLinkLength = 0;
        private const int RiskCardsPanelHeight = 158;
        private const int SB_BOTH = 3;
        private const string SummaryLinkText = "← Общий результат анализа";

        [DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        [DllImport("user32.dll")]
        private static extern bool HideCaret(IntPtr hWnd);

        public FormAnalyze(
            string connectionString,
            string database,
            string user)
        {
            InitializeComponent();
            ConfigureDashboardLayout();
            this.FormClosed += FormAnalyze_FormClosed;

            _connectionString = connectionString;
            _database = database;
            _user = user;
            _databaseService = new DatabaseService(_connectionString);

            lblConnectionInfo.Text =
                $"База: {_database} | Пользователь: {_user}";

            LoadDatabaseStructure();
            ShowInitialSummary();
            txtSummary.Resize += txtSummary_Resize;
            txtSummary.Enter += (s, e) => HideSummaryCaret();
            txtSummary.MouseDown += txtSummary_MouseDown;
            txtSummary.MouseMove += txtSummary_MouseMove;
            txtSummary.MouseLeave += txtSummary_MouseLeave;
            panelCardsViewport.Resize += (s, e) => ClampRiskCardsPosition();
            panelSummaryCard.Resize += (s, e) => PositionWelcomeShield();
            dgvChecks.SelectionChanged += dgvChecks_SelectionChanged;
            dgvChecks.CellClick += dgvChecks_CellClick;
            treeDatabase.AfterSelect += treeDatabase_AfterSelect;
        }
        private void FormAnalyze_FormClosed(object? sender, FormClosedEventArgs e)
        {
            if (!_isBackButtonClicked)
            {
                Application.Exit();
            }
        }

        private void LoadDatabaseStructure()
        {
            try
            {
                treeDatabase.Nodes.Clear();

                TreeNode rootNode = new TreeNode(_database);
                TreeNode schemasRoot = new TreeNode("Схемы");

                rootNode.Nodes.Add(schemasRoot);

                List<string> schemas = _databaseService.GetSchemaNames();

                foreach (string schema in schemas)
                {
                    TreeNode schemaNode = new TreeNode(schema);

                    TreeNode tablesNode = new TreeNode("Таблицы");
                    TreeNode viewsNode = new TreeNode("Представления");
                    TreeNode sequencesNode = new TreeNode("Последовательности");
                    TreeNode functionsNode = new TreeNode("Функции");

                    schemaNode.Nodes.Add(tablesNode);
                    schemaNode.Nodes.Add(viewsNode);
                    schemaNode.Nodes.Add(sequencesNode);
                    schemaNode.Nodes.Add(functionsNode);

                    LoadTables(schema, tablesNode);
                    LoadViews(schema, viewsNode);
                    LoadSequences(schema, sequencesNode);
                    LoadFunctions(schema, functionsNode);

                    schemasRoot.Nodes.Add(schemaNode);
                }

                treeDatabase.Nodes.Add(rootNode);

                rootNode.Expand();
                schemasRoot.Expand();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка загрузки структуры",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void LoadTables(string schemaName, TreeNode tablesNode)
        {
            foreach (string table in _databaseService.GetTableNames(schemaName))
            {
                tablesNode.Nodes.Add(table);
            }
        }

        private void LoadFunctions(string schemaName, TreeNode functionsNode)
        {
            foreach (string function in _databaseService.GetFunctionNames(schemaName))
            {
                functionsNode.Nodes.Add(function);
            }
        }

        private void LoadViews(string schemaName, TreeNode viewsNode)
        {
            foreach (string view in _databaseService.GetViewNames(schemaName))
            {
                viewsNode.Nodes.Add(view);
            }
        }

        private void LoadSequences(string schemaName, TreeNode sequencesNode)
        {
            foreach (string sequence in _databaseService.GetSequenceNames(schemaName))
            {
                sequencesNode.Nodes.Add(sequence);
            }
        }

        private string GetRiskLevel(int score)
        {
            if (score <= 5)
                return "Минимальный";
            if (score <= 12)
                return "Низкий";
            if (score <= 22)
                return "Средний";
            if (score <= 35)
                return "Высокий";

            return "Критический";
        }

        private void btnAnalyze_Click(object sender, EventArgs e)
        {
            try
            {
                SecurityAnalyzer analyzer = new SecurityAnalyzer(_connectionString);

                List<AnalysisResult> results = analyzer.Analyze();
                EnsureUsageResultPresence(results);
                _analyzedSchemaCount = GetAnalyzedSchemaCount(results);
                List<AnalysisResult> displayResults = BuildDisplayResults(results);

                _lastResults = displayResults;
                _isInitialSummaryVisible = false;
                ShowAnalysisDashboardLayout();

                BindResultsToGrid(displayResults);

                dgvChecks.Columns["Count"].Visible = false;
                dgvChecks.Columns["Details"].Visible = false;

                dgvChecks.Columns["Criterion"].HeaderText = "Критерий";
                dgvChecks.Columns["Result"].HeaderText = "Описание риска";
                dgvChecks.Columns["Score"].HeaderText = "Баллы";

                StyleDataGridView();

                FillRiskCards(displayResults);

                int riskScore = displayResults.Sum(r => r.Score);

                string riskLevel = GetRiskLevel(riskScore);

                lblRiskLevel.Text = $"Риск: {riskLevel}";
                lblRiskScore.Text = $"Баллы: {riskScore}";

                SetRiskColor(riskLevel);
                ShowGeneralSummary(displayResults, riskLevel, riskScore);
            }

            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Ошибка анализа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void ShowInitialSummary()
        {
            _isInitialSummaryVisible = true;
            panelCardsContainer.Visible = false;
            panelCardsContainer.Height = 0;
            btnCardsLeft.Visible = false;
            btnCardsRight.Visible = false;
            lblRiskLevel.Visible = false;
            lblRiskScore.Visible = false;
            panelTable.Visible = false;
            splitContainerContent.Panel1Collapsed = true;
            picWelcomeShield.Visible = true;
            PositionWelcomeShield();

            txtSummary.Clear();
            ResetSummaryInlineLink();
            txtSummary.SelectionAlignment = HorizontalAlignment.Center;

            AppendInitialTopSpacing();
            AppendCenteredTitle("Подключение установлено", Color.FromArgb(30, 86, 160));
            AppendCenteredText(
                "База данных успешно подключена. Для проверки безопасности схем нажмите кнопку «Анализ»."
            );
            AppendCenteredText(
                "После завершения проверки здесь появится общий результат анализа и подробная информация о найденных рисках."
            );

            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            ActiveControl = btnAnalyze;
            btnAnalyze.Focus();
            HideSummaryCaret();
        }

        private void ShowAnalysisDashboardLayout()
        {
            panelDetails.Dock = DockStyle.Fill;
            splitContainerContent.Panel1Collapsed = false;
            splitContainerContent.SplitterDistance = Math.Max(
                180,
                splitContainerContent.Height / 2
            );
            btnCardsLeft.Visible = true;
            btnCardsRight.Visible = true;
            lblRiskLevel.Visible = true;
            lblRiskScore.Visible = true;
            panelTable.Visible = true;
            picWelcomeShield.Visible = false;
            splitContainerMain.Panel2.PerformLayout();
        }

        private void txtSummary_Resize(object? sender, EventArgs e)
        {
            if (_isInitialSummaryVisible)
                ShowInitialSummary();
        }

        private void AppendInitialTopSpacing()
        {
            int emptyLines = Math.Max(3, txtSummary.ClientSize.Height / 95);
            txtSummary.SelectionFont = new Font("Segoe UI", 10, FontStyle.Regular);
            txtSummary.AppendText(new string('\n', emptyLines));
        }

        private void AppendCenteredTitle(string text, Color color)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Center;
            txtSummary.SelectionColor = color;
            txtSummary.SelectionFont = new Font("Segoe UI Semibold", 18, FontStyle.Bold);
            txtSummary.AppendText(text + Environment.NewLine + Environment.NewLine);
        }

        private void AppendCenteredSection(string text)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Center;
            txtSummary.SelectionColor = Color.FromArgb(37, 99, 235);
            txtSummary.SelectionFont = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            txtSummary.AppendText(text + Environment.NewLine);
        }

        private void AppendCenteredText(string text)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Center;
            txtSummary.SelectionColor = Color.FromArgb(31, 41, 55);
            txtSummary.SelectionFont = new Font("Segoe UI", 10.5F, FontStyle.Regular);
            txtSummary.AppendText(text + Environment.NewLine + Environment.NewLine);
        }

        private List<AnalysisResult> BuildDisplayResults(
            IEnumerable<AnalysisResult> results)
        {
            return results
                .Where(x => !IsSchemaCountInfoResult(x))
                .ToList();
        }

        private int GetAnalyzedSchemaCount(IEnumerable<AnalysisResult> results)
        {
            AnalysisResult? schemaCountResult = results.FirstOrDefault(
                x => IsSchemaCountInfoResult(x)
            );

            if (schemaCountResult != null && schemaCountResult.Count > 0)
                return schemaCountResult.Count;

            return _databaseService.GetSchemaNames().Count;
        }

        private bool IsSchemaCountInfoResult(AnalysisResult result)
        {
            return result.Criterion == "Структура схем" &&
                result.Result.StartsWith(
                    "Количество пользовательских схем:",
                    StringComparison.OrdinalIgnoreCase
                );
        }

        private void ShowGeneralSummary(
            List<AnalysisResult> results,
            string riskLevel,
            int riskScore)
        {
            BeginSummaryContent(includeBackLink: false);
            picWelcomeShield.Visible = false;

            Color titleColor =
                riskLevel == "Критический" ? Color.DarkRed :
                riskLevel == "Высокий" ? Color.Red :
                riskLevel == "Средний" ? Color.DarkOrange :
                Color.RoyalBlue;

            AppendTitle("Общий результат анализа", titleColor);

            int problemCount =
                results.Count(r => r.Score > 0);

            AppendSection("Сводка");
            AppendText(
                $"Проанализировано схем: {_analyzedSchemaCount}" + Environment.NewLine +
                $"Обнаружено проблем: {problemCount}" + Environment.NewLine +
                $"Итоговый уровень риска: {riskLevel}" + Environment.NewLine +
                $"Сумма баллов: {riskScore}"
            );

            var mainRisks = results
                .Where(r => r.Score > 0)
                .OrderByDescending(r => r.Score)
                .Take(5)
                .Select(r =>
                {
                    if (r.Criterion.Contains("SECURITY DEFINER"))
                        return "• Обнаружены небезопасные SECURITY DEFINER функции";

                    if (r.Criterion == "search_path")
                        return "• Обнаружены проблемы с путём поиска search_path";

                    if (r.Criterion == "EXECUTE предоставлен PUBLIC")
                        return $"• {r.Result}";

                    if (r.Criterion == "USAGE предоставлен PUBLIC")
                        return $"• {r.Result}";

                    if (r.Criterion == "CREATE в схемах")
                        return $"• {r.Result}";

                    if (r.Criterion == "Схема принадлежит суперпользователю")
                        return $"• {r.Result}";

                    if (r.Criterion == "Дубликаты функций")
                        return "• Найдены функции с одинаковыми именами";

                    if (r.Criterion == "Дубликаты таблиц")
                        return "• Найдены таблицы с одинаковыми именами в разных схемах";

                    return $"• {r.Result}";
                })
                .Distinct()
                .ToList();

            AppendSection("Основные риски");

            if (mainRisks.Count > 0)
                AppendText(string.Join(Environment.NewLine, mainRisks));
            else
                AppendText("Серьёзных проблем безопасности не обнаружено.");

            AppendSection("Рекомендация");

            if (riskLevel == "Критический" || riskLevel == "Высокий")
            {
                AppendText(
                    "Рекомендуется пересмотреть настройки схем, прав доступа и функций перед использованием базы данных в рабочей среде."
                );
            }
            else
            {
                AppendText(
                    "Конфигурация выглядит приемлемо, но рекомендуется периодически повторять анализ безопасности."
                );
            }

            ScrollSummaryToTop();
        }


        private void FillRiskCards(List<AnalysisResult> results)
        {
            panelCardsContainer.Visible = true;
            panelCardsContainer.Height = RiskCardsPanelHeight;
            btnCardsLeft.Visible = true;
            btnCardsRight.Visible = true;

            flowRiskCards.Controls.Clear();
            flowRiskCards.Location = new Point(0, 0);
            flowRiskCards.Padding = new Padding(10, 8, 10, 6);
            flowRiskCards.BackColor = Color.FromArgb(245, 247, 250);
            flowRiskCards.AutoScroll = false;
            flowRiskCards.WrapContents = false;
            flowRiskCards.FlowDirection = FlowDirection.LeftToRight;

            var grouped = results
                .Where(r => r.Score > 0)
                .GroupBy(r => GetCardGroupKey(r.Criterion))
                .Select(g => new AnalysisResult(
                    g.Key,
                    string.Join(
                        Environment.NewLine,
                        g.Select(x => x.Result)
                    ),
                    g.Sum(x => x.Score),
                    GetGroupedCardCount(g.Key, g),
                    BuildGroupedDetails(g)
                ))
                .ToList();

            if (grouped.Count == 0)
            {
                grouped.Add(new AnalysisResult(
                    "Риски не обнаружены",
                    "",
                    0
                ));
            }

            foreach (var item in grouped)
            {
                Panel card = CreateRiskCard(item);
                flowRiskCards.Controls.Add(card);
            }

            UpdateRiskCardsTrackSize();
            HideRiskCardScrollBars();
        }

        private Panel CreateRiskCard(AnalysisResult item)
        {
            Color severityColor = GetSeverityColor(item.Score);
            Color normalBackColor = GetCardBackColor(item.Score);
            Color hoverBackColor = GetCardHoverColor(item.Score);

            Panel card = new Panel();
            card.Width = 258;
            card.Height = 122;
            card.Margin = new Padding(8, 6, 8, 6);
            card.Padding = new Padding(0);
            card.BackColor = normalBackColor;
            card.BorderStyle = BorderStyle.None;
            card.Cursor = Cursors.Hand;
            card.Tag = "RiskCard";

            Panel accentBar = new Panel();
            accentBar.Dock = DockStyle.Left;
            accentBar.Width = 6;
            accentBar.BackColor = severityColor;

            Label title = new Label();
            title.Text = item.Criterion;
            title.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(55, 65, 81);
            title.Location = new Point(22, 15);
            title.Size = new Size(218, 24);
            title.AutoEllipsis = true;
            title.BackColor = Color.Transparent;
            title.Cursor = Cursors.Hand;

            Label value = new Label();
            value.Text = item.Count > 0
                ? $"Найдено: {item.Count}"
                : "Не обнаружено";
            value.Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold);
            value.ForeColor = severityColor;
            value.Location = new Point(22, 45);
            value.Size = new Size(220, 34);
            value.AutoEllipsis = true;
            value.BackColor = Color.Transparent;
            value.Cursor = Cursors.Hand;

            Label caption = new Label();
            caption.Text = GetRiskCaption(item);
            caption.Font = new Font("Segoe UI", 8, FontStyle.Regular);
            caption.ForeColor = Color.FromArgb(107, 114, 128);
            caption.Location = new Point(23, 88);
            caption.Size = new Size(218, 22);
            caption.AutoEllipsis = true;
            caption.BackColor = Color.Transparent;
            caption.Cursor = Cursors.Hand;

            card.Controls.Add(title);
            card.Controls.Add(value);
            card.Controls.Add(caption);
            card.Controls.Add(accentBar);

            AttachCardClick(card, item);
            AttachCardHover(card, normalBackColor, hoverBackColor);

            return card;
        }

        private Color GetSeverityColor(int score)
        {
            if (score >= 7)
                return Color.FromArgb(153, 27, 27);
            if (score >= 5)
                return Color.FromArgb(220, 38, 38);
            if (score >= 2)
                return Color.FromArgb(217, 119, 6);
            if (score > 0)
                return Color.FromArgb(37, 99, 235);

            return Color.FromArgb(22, 163, 74);
        }

        private Color GetCardBackColor(int score)
        {
            if (score >= 7)
                return Color.FromArgb(255, 247, 247);
            if (score >= 5)
                return Color.FromArgb(255, 250, 250);
            if (score >= 2)
                return Color.FromArgb(255, 251, 235);
            if (score > 0)
                return Color.FromArgb(248, 251, 255);

            return Color.FromArgb(248, 253, 250);
        }

        private Color GetCardHoverColor(int score)
        {
            if (score >= 7)
                return Color.FromArgb(254, 226, 226);
            if (score >= 5)
                return Color.FromArgb(255, 237, 237);
            if (score >= 2)
                return Color.FromArgb(254, 243, 199);
            if (score > 0)
                return Color.FromArgb(239, 246, 255);

            return Color.FromArgb(236, 253, 245);
        }

        private string GetRiskCaption(AnalysisResult item)
        {
            if (item.Score == 0)
                return "Минимальный";
            if (item.Score >= 7)
                return "Критический";
            if (item.Score >= 5)
                return "Высокий";
            if (item.Score >= 2)
                return "Средний";

            return "Низкий";
        }

        private string GetCardGroupKey(string criterion)
        {
            if (criterion.Contains("SECURITY DEFINER"))
                return "SECURITY DEFINER";

            if (criterion == "search_path")
                return "search_path";

            return criterion;
        }

        private string BuildGroupedDetails(IEnumerable<AnalysisResult> items)
        {
            var itemList = items.ToList();

            if (itemList.Count == 1)
                return itemList[0].Details;

            return string.Join(
                Environment.NewLine + Environment.NewLine,
                itemList.Select(x =>
                    x.Result + Environment.NewLine +
                    (string.IsNullOrWhiteSpace(x.Details)
                        ? "Подробности не указаны."
                        : x.Details))
            );
        }

        private int GetGroupedCardCount(
            string groupKey,
            IEnumerable<AnalysisResult> items)
        {
            var itemList = items.ToList();

            if (groupKey != "SECURITY DEFINER")
                return itemList.Sum(x => x.Count);

            HashSet<string> functions = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase
            );

            foreach (var item in itemList)
            {
                foreach (string line in item.Details.Split(
                    new[] { "\r\n", "\n" },
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    string value = ExtractFunctionIdentity(line);

                    if (!string.IsNullOrWhiteSpace(value))
                        functions.Add(value);
                }
            }

            return functions.Count > 0
                ? functions.Count
                : itemList.Sum(x => x.Count);
        }

        private string ExtractFunctionIdentity(string line)
        {
            const string functionMarker = "Функция ";
            const string schemaMarker = " в схеме ";

            int functionStart = line.IndexOf(functionMarker);
            int schemaStart = line.IndexOf(schemaMarker);

            if (functionStart < 0 || schemaStart < 0 || schemaStart <= functionStart)
                return "";

            functionStart += functionMarker.Length;

            string functionName = line
                .Substring(functionStart, schemaStart - functionStart)
                .Trim()
                .TrimEnd('(', ')');

            string schemaName = line
                .Substring(schemaStart + schemaMarker.Length)
                .Trim()
                .TrimEnd('.', ';');

            if (string.IsNullOrWhiteSpace(functionName) ||
                string.IsNullOrWhiteSpace(schemaName))
            {
                return "";
            }

            return $"{schemaName}.{functionName}";
        }

        private void ConfigureDashboardLayout()
        {
            BackColor = Color.FromArgb(245, 247, 250);
            splitContainerMain.Panel2.BackColor = Color.FromArgb(245, 247, 250);
            splitContainerContent.BackColor = Color.FromArgb(245, 247, 250);
            splitContainerContent.FixedPanel = FixedPanel.None;
            splitContainerContent.IsSplitterFixed = false;
            splitContainerContent.Panel1MinSize = 150;
            splitContainerContent.Panel2MinSize = 180;
            splitContainerContent.SplitterWidth = 6;
            picWelcomeShield.Image = Properties.Resources.WelcomeShield;
            picWelcomeShield.SizeMode = PictureBoxSizeMode.Zoom;
            picWelcomeShield.Visible = false;
            PositionWelcomeShield();

            StyleDataGridView();
            StyleDetailsPanel();
            StyleRiskCardsPanel();
            StyleTopBarButtons();
        }

        private void PositionWelcomeShield()
        {
            int topPadding = panelSummaryCard.Padding.Top + 12;
            int x = (panelSummaryCard.ClientSize.Width - picWelcomeShield.Width) / 2;
            picWelcomeShield.Location = new Point(Math.Max(0, x), topPadding);
            picWelcomeShield.BringToFront();
        }

        private void BindResultsToGrid(List<AnalysisResult> results)
        {
            dgvChecks.DataSource = null;
            dgvChecks.DataSource = results;
        }

        private void EnsureUsageResultPresence(List<AnalysisResult> results)
        {
            bool hasUsage = results.Any(r => r.Criterion == "USAGE предоставлен PUBLIC");

            if (hasUsage)
                return;

            Debug.WriteLine("USAGE criterion was missing in results; adding fallback row for UI consistency.");

            results.Add(new AnalysisResult(
                "USAGE предоставлен PUBLIC",
                "USAGE для PUBLIC не обнаружен",
                0,
                0,
                "Риск не обнаружен. Схем с общим USAGE для PUBLIC не найдено."
            ));
        }

        private void StyleTopBarButtons()
        {
            StyleDashboardButton(
                btnAnalyze,
                ColorTranslator.FromHtml("#1976D2"),
                ColorTranslator.FromHtml("#1565C0")
            );

            StyleDashboardButton(
                btnBack,
                ColorTranslator.FromHtml("#315C9B"),
                ColorTranslator.FromHtml("#3B6CB7")
            );
        }

        private void StyleDashboardButton(
            System.Windows.Forms.Button button,
            Color normalColor,
            Color hoverColor)
        {
            button.BackColor = normalColor;
            button.ForeColor = Color.White;
            button.Cursor = Cursors.Hand;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Padding = new Padding(8, 0, 8, 0);
            button.UseVisualStyleBackColor = false;

            button.MouseEnter += (s, e) => button.BackColor = hoverColor;
            button.MouseLeave += (s, e) => button.BackColor = normalColor;
            button.Resize += (s, e) => ApplyButtonRadius(button, 8);

            ApplyButtonRadius(button, 8);
        }

        private void ApplyButtonRadius(System.Windows.Forms.Button button, int radius)
        {
            Rectangle bounds = new Rectangle(0, 0, button.Width, button.Height);
            int diameter = radius * 2;

            using GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();

            button.Region = new Region(path);
        }

        private void StyleDataGridView()
        {
            dgvChecks.EnableHeadersVisualStyles = false;
            dgvChecks.BorderStyle = BorderStyle.None;
            dgvChecks.BackgroundColor = Color.White;
            dgvChecks.GridColor = Color.FromArgb(226, 232, 240);
            dgvChecks.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvChecks.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgvChecks.RowHeadersVisible = false;
            dgvChecks.ReadOnly = true;
            dgvChecks.AllowUserToAddRows = false;
            dgvChecks.AllowUserToDeleteRows = false;
            dgvChecks.AllowUserToResizeRows = false;
            dgvChecks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvChecks.MultiSelect = false;
            dgvChecks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvChecks.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvChecks.ColumnHeadersHeight = 42;
            dgvChecks.RowTemplate.Height = 38;

            dgvChecks.Font = new Font("Segoe UI", 10);

            dgvChecks.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(30, 86, 160);
            dgvChecks.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvChecks.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI Semibold", 10, FontStyle.Bold);
            dgvChecks.ColumnHeadersDefaultCellStyle.Alignment =
                DataGridViewContentAlignment.MiddleLeft;
            dgvChecks.ColumnHeadersDefaultCellStyle.Padding =
                new Padding(10, 0, 8, 0);

            dgvChecks.DefaultCellStyle.BackColor = Color.White;
            dgvChecks.DefaultCellStyle.ForeColor = Color.FromArgb(31, 41, 55);
            dgvChecks.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(59, 130, 246);
            dgvChecks.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvChecks.DefaultCellStyle.Padding = new Padding(10, 0, 8, 0);

            dgvChecks.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(248, 250, 252);
            dgvChecks.AlternatingRowsDefaultCellStyle.SelectionBackColor =
                Color.FromArgb(59, 130, 246);
            dgvChecks.AlternatingRowsDefaultCellStyle.SelectionForeColor =
                Color.White;

            if (dgvChecks.Columns.Contains("Score"))
            {
                dgvChecks.Columns["Score"].DefaultCellStyle.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvChecks.Columns["Score"].HeaderCell.Style.Alignment =
                    DataGridViewContentAlignment.MiddleCenter;
                dgvChecks.Columns["Score"].FillWeight = 52;
            }

            if (dgvChecks.Columns.Contains("Criterion"))
                dgvChecks.Columns["Criterion"].FillWeight = 110;

            if (dgvChecks.Columns.Contains("Result"))
                dgvChecks.Columns["Result"].FillWeight = 220;

            dgvChecks.CellFormatting -= dgvChecks_CellFormatting;
            dgvChecks.CellFormatting += dgvChecks_CellFormatting;
        }

        private void StyleDetailsPanel()
        {
            panelDetails.BackColor = Color.FromArgb(245, 247, 250);
            panelDetails.Padding = new Padding(14, 12, 14, 14);
            panelSummaryCard.BackColor = Color.White;
            panelSummaryCard.BorderStyle = BorderStyle.None;
            panelSummaryCard.Paint -= panelSummaryCard_Paint;
            panelSummaryCard.Paint += panelSummaryCard_Paint;

            lblDetailsTitle.ForeColor = Color.FromArgb(30, 64, 120);
            lblDetailsTitle.Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold);
            lblDetailsTitle.Visible = false;

            txtSummary.BackColor = Color.White;
            txtSummary.ForeColor = Color.FromArgb(31, 41, 55);
            txtSummary.Font = new Font("Segoe UI", 10);
            txtSummary.BorderStyle = BorderStyle.None;
            txtSummary.ReadOnly = true;
            txtSummary.TabStop = false;
            txtSummary.Cursor = Cursors.Arrow;
            txtSummary.HideSelection = true;

            txtSummary.BringToFront();
        }

        private void StyleRiskCardsPanel()
        {
            panelCardsContainer.BackColor = Color.FromArgb(245, 247, 250);
            panelCardsContainer.Visible = false;
            panelCardsContainer.Height = 0;
            btnCardsLeft.Visible = false;
            btnCardsRight.Visible = false;

            flowRiskCards.AutoScroll = false;
            flowRiskCards.WrapContents = false;
            flowRiskCards.FlowDirection = FlowDirection.LeftToRight;
            flowRiskCards.BackColor = Color.FromArgb(245, 247, 250);
            flowRiskCards.Location = new Point(0, 0);
            panelCardsViewport.BackColor = Color.FromArgb(245, 247, 250);

            StyleRiskCardScrollButton(btnCardsLeft);
            StyleRiskCardScrollButton(btnCardsRight);
        }

        private void StyleRiskCardScrollButton(System.Windows.Forms.Button button)
        {
            button.BackColor = Color.FromArgb(245, 247, 250);
            button.ForeColor = Color.FromArgb(71, 85, 105);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 240, 254);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(219, 234, 254);
            button.Cursor = Cursors.Hand;
            button.TabStop = false;
        }

        private void btnCardsLeft_Click(object sender, EventArgs e)
        {
            ScrollRiskCards(-260);
        }

        private void btnCardsRight_Click(object sender, EventArgs e)
        {
            ScrollRiskCards(260);
        }

        private void ScrollRiskCards(int delta)
        {
            if (!flowRiskCards.IsHandleCreated || flowRiskCards.Controls.Count == 0)
                return;

            UpdateRiskCardsTrackSize();

            int current = -flowRiskCards.Left;
            int max = GetRiskCardsMaxOffset();
            int target = Math.Max(0, Math.Min(max, current + delta));

            flowRiskCards.Left = -target;
        }

        private void HideRiskCardScrollBars()
        {
            flowRiskCards.AutoScroll = false;
            flowRiskCards.PerformLayout();

            if (flowRiskCards.IsHandleCreated)
                ShowScrollBar(flowRiskCards.Handle, SB_BOTH, false);
        }

        private void UpdateRiskCardsTrackSize()
        {
            Size preferredSize = flowRiskCards.GetPreferredSize(Size.Empty);
            flowRiskCards.Width = Math.Max(panelCardsViewport.ClientSize.Width, preferredSize.Width + 8);
            flowRiskCards.Height = Math.Max(panelCardsViewport.ClientSize.Height, RiskCardsPanelHeight - 18);
            ClampRiskCardsPosition();
        }

        private void ClampRiskCardsPosition()
        {
            int max = GetRiskCardsMaxOffset();
            int current = Math.Min(max, Math.Max(0, -flowRiskCards.Left));
            flowRiskCards.Left = -current;
            flowRiskCards.Top = 0;
        }

        private int GetRiskCardsMaxOffset()
        {
            return Math.Max(0, flowRiskCards.Width - panelCardsViewport.ClientSize.Width);
        }

        private void dgvChecks_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 ||
                !dgvChecks.Columns.Contains("Result") ||
                e.ColumnIndex != dgvChecks.Columns["Result"].Index)
            {
                return;
            }

            if (dgvChecks.Rows[e.RowIndex].DataBoundItem is not AnalysisResult item)
                return;

            e.Value = GetDisplayResultText(item);
            e.FormattingApplied = true;
        }

        private string GetDisplayResultText(AnalysisResult item)
        {
            return item.Criterion switch
            {
                "SECURITY DEFINER функции" =>
                    item.Score > 0
                        ? "Обнаружены SECURITY DEFINER функции."
                        : "SECURITY DEFINER функции не обнаружены.",
                "SECURITY DEFINER без фиксированного пути поиска" =>
                    item.Score > 0
                        ? "Есть SECURITY DEFINER функции без фиксированного search_path."
                        : "Для SECURITY DEFINER функций риск по search_path не выявлен.",
                "Дубликаты функций" =>
                    item.Score > 0
                        ? "Обнаружены дубликаты функций между схемами."
                        : "Дубликаты функций между схемами не обнаружены.",
                "Дубликаты таблиц" =>
                    item.Score > 0
                        ? "Обнаружены дубликаты таблиц между схемами."
                        : "Дубликаты таблиц между схемами не обнаружены.",
                "CREATE в схемах" =>
                    item.Score > 0 && item.Result.Contains("PUBLIC", StringComparison.OrdinalIgnoreCase)
                        ? "CREATE предоставлен PUBLIC."
                        : item.Score > 0
                            ? "CREATE предоставлен ролям вне владельцев схем."
                            : "Небезопасное распределение CREATE не обнаружено.",
                "Схема принадлежит суперпользователю" =>
                    item.Score > 0
                        ? "Обнаружены схемы, принадлежащие суперпользователю."
                        : "Схемы, принадлежащие суперпользователю, не обнаружены.",
                "search_path" when item.Result.Contains("присутствует") =>
                    "Схема public присутствует в пути поиска",
                "search_path" when item.Result.Contains("первым") =>
                    "Схема public расположена первой в пути поиска",
                "search_path" =>
                    "Схема public не используется в пути поиска",
                "EXECUTE предоставлен PUBLIC" =>
                    item.Score > 0
                        ? "EXECUTE предоставлен PUBLIC."
                        : "EXECUTE для PUBLIC не обнаружен.",
                "USAGE предоставлен PUBLIC" =>
                    item.Score > 0
                        ? "USAGE предоставлен PUBLIC."
                        : "USAGE для PUBLIC не обнаружен.",
                "Структура схем" when item.Result.Contains("CREATE") =>
                    "Используется только схема public с правом CREATE для PUBLIC",
                "Структура схем" when item.Score > 0 =>
                    "Используется только схема public",
                "Структура схем" =>
                    "Используются пользовательские схемы помимо public",
                _ => item.Score > 0
                    ? "Выявлены признаки риска по выбранному критерию."
                    : "Опасные признаки по выбранному критерию не обнаружены."
            };
        }

        private void panelSummaryCard_Paint(object? sender, PaintEventArgs e)
        {
            using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
            Rectangle border = new Rectangle(
                0,
                0,
                panelSummaryCard.Width - 1,
                panelSummaryCard.Height - 1
            );

            e.Graphics.DrawRectangle(borderPen, border);
        }

        private void AttachCardClick(Control control, AnalysisResult item)
        {
            control.Click += (s, e) => ShowDetails(item);
            control.Cursor = Cursors.Hand;

            foreach (Control child in control.Controls)
            {
                AttachCardClick(child, item);
            }
        }

        private void AttachCardHover(Control control, Color normalBackColor, Color hoverBackColor)
        {
            control.MouseEnter += (s, e) =>
            {
                Panel? card = FindRiskCard(control);

                if (card != null)
                    card.BackColor = hoverBackColor;
            };

            control.MouseLeave += (s, e) =>
            {
                Panel? card = FindRiskCard(control);

                if (card != null &&
                    !card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                {
                    card.BackColor = normalBackColor;
                }
            };

            foreach (Control child in control.Controls)
            {
                AttachCardHover(child, normalBackColor, hoverBackColor);
            }
        }

        private Panel? FindRiskCard(Control control)
        {
            Control? current = control;

            while (current != null)
            {
                if (current is Panel panel &&
                    panel.Tag?.ToString() == "RiskCard")
                {
                    return panel;
                }

                current = current.Parent;
            }

            return null;
        }

        private void ShowDetails(AnalysisResult item)
        {
            if (item.Criterion.Contains("SECURITY DEFINER без фиксированного"))
            {
                ShowSecurityDefinerSearchPathDetails(item);
                return;
            }

            if (item.Criterion.Contains("SECURITY DEFINER"))
            {
                ShowSecurityDefinerDetails(item);
                return;
            }

            switch (item.Criterion)
            {
                case "CREATE в схемах":
                    ShowCreateDetails(item);
                    break;
                case "Схема принадлежит суперпользователю":
                    ShowSchemaOwnerDetails(item);
                    break;
                case "EXECUTE предоставлен PUBLIC":
                    ShowExecuteDetails(item);
                    break;
                case "USAGE предоставлен PUBLIC":
                    ShowUsageDetails(item);
                    break;
                case "search_path":
                    ShowSearchPathDetails(item);
                    break;
                case "Дубликаты функций":
                    ShowDuplicateFunctionsDetails(item);
                    break;
                case "Дубликаты таблиц":
                    ShowDuplicateTablesDetails(item);
                    break;
                case "Структура схем":
                    ShowSchemaStructureDetails(item);
                    break;
                default:
                    ShowDefaultDetails(item);
                    break;
            }
        }

        private void ShowDuplicateFunctionsDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "Дубликаты функций",
                item.Score > 0
                    ? "В разных схемах обнаружены функции с одинаковыми именами."
                    : "Опасные признаки по критерию дубликатов функций не обнаружены.",
                item.Result,
                item.Details,
                item.Score > 0
                    ? "При вызове функции без указания схемы PostgreSQL использует search_path. Это может привести к выполнению не той функции."
                    : "Конфликтов имён функций между схемами не выявлено.",
                item.Score > 0
                    ? "Для критически важных функций рекомендуется явно указывать схему при вызове."
                    : "Специальные корректирующие действия по этому критерию не требуются."
            );
        }

        private void ShowDuplicateTablesDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "Дубликаты таблиц",
                item.Score > 0
                    ? "В разных схемах обнаружены таблицы с одинаковыми именами."
                    : "Опасные признаки по критерию дубликатов таблиц не обнаружены.",
                item.Result,
                item.Details,
                item.Score > 0
                    ? "При неявном обращении к таблице может использоваться одноимённый объект из другой схемы."
                    : "Конфликтов имён таблиц между схемами не выявлено.",
                item.Score > 0
                    ? "Для критичных таблиц используйте явное указание схемы и проверьте необходимость одинаковых имён."
                    : "Дополнительные корректирующие действия по этому критерию не требуются."
            );
        }

        private void ShowCreateDetails(AnalysisResult item)
        {
            bool publicCreate = item.Result.Contains(
                "PUBLIC",
                StringComparison.OrdinalIgnoreCase
            );

            ShowRiskReport(
                item,
                "CREATE в схемах",
                item.Score > 0
                    ? item.Result
                    : "Опасные признаки по критерию CREATE в схемах не обнаружены.",
                item.Result,
                item.Details,
                item.Score > 0 && publicCreate
                    ? "Наличие CREATE у PUBLIC означает максимально широкий круг ролей, которые фактически могут создавать объекты в схемах."
                    : item.Score > 0
                        ? "Расширенное распределение CREATE влияет на контроль структуры схем и повышает риск нежелательных изменений."
                    : "Избыточного распределения CREATE между ролями не выявлено.",
                item.Score > 0 && publicCreate
                    ? "В первую очередь отзовите CREATE у PUBLIC. Далее оставьте CREATE только административным ролям и ролям миграций."
                    : item.Score > 0
                        ? "Ограничьте CREATE минимально необходимым набором ролей и регулярно проверяйте, кто фактически имеет это право."
                    : "Текущая модель выдачи CREATE по этому критерию выглядит приемлемо."
            );
        }

        private void ShowSchemaOwnerDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "Схема принадлежит суперпользователю",
                item.Score > 0
                    ? "Обнаружены схемы, принадлежащие суперпользователю."
                    : "Опасные признаки по критерию владельца схемы не обнаружены.",
                item.Count > 0 ? $"{item.Count} схем" : "Не обнаружено",
                item.Details,
                item.Score > 0
                    ? "Владение схемами от имени суперпользователя усложняет соблюдение принципа минимальных привилегий."
                    : "Схемы не закреплены за владельцами-суперпользователями по проверяемому набору.",
                item.Score > 0
                    ? "Назначьте владельцами схем специализированные роли без прав суперпользователя и отделите владельцев объектов от ролей приложения."
                    : "Дополнительные изменения по владельцам схем в рамках этого критерия не требуются."
            );
        }

        private void ShowExecuteDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "EXECUTE предоставлен PUBLIC",
                item.Score > 0
                    ? item.Result
                    : "Опасные признаки по критерию EXECUTE для PUBLIC не обнаружены.",
                item.Count > 0 ? $"{item.Count} функций" : "Не обнаружено",
                item.Details,
                item.Score > 0
                    ? "EXECUTE для PUBLIC расширяет круг ролей, которые могут вызывать функции, и увеличивает поверхность доступа."
                    : "Публичная доступность выполнения функций не выявлена.",
                item.Score > 0
                    ? "Ограничьте EXECUTE для PUBLIC и выдавайте право выполнения только целевым ролям."
                    : "Точечные ограничения EXECUTE по этому критерию не требуются."
            );
        }

        private void ShowUsageDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "USAGE предоставлен PUBLIC",
                item.Score > 0
                    ? "PUBLIC имеет общий доступ к одной или нескольким схемам."
                    : "Опасные признаки по критерию USAGE для PUBLIC не обнаружены.",
                item.Count > 0 ? $"{item.Count} схем" : "Не обнаружено",
                item.Details,
                item.Score > 0
                    ? "USAGE позволяет обращаться к объектам внутри схемы при наличии соответствующих прав на сами объекты. Чем шире доступ к схемам, тем сложнее контролировать поверхность доступа."
                    : "Общего доступа PUBLIC к пользовательским схемам по этому критерию не выявлено.",
                item.Score > 0
                    ? "Ограничьте USAGE для PUBLIC и выдавайте доступ к схемам только нужным ролям."
                    : "Дополнительное ужесточение USAGE по этому критерию не требуется."
            );
        }

        private void ShowSearchPathDetails(AnalysisResult item)
        {
            string status;
            string found;
            string risks;
            string recommendation;

            if (item.Result.Contains("первым", StringComparison.OrdinalIgnoreCase))
            {
                status = "Схема public расположена первой в search_path текущей сессии.";
                found = "В search_path PostgreSQL схема public находится на первой позиции.";
                risks = "Такой порядок поиска может повлиять на безопасность разрешения имён объектов при вызовах без явного указания схемы.";
                recommendation = "Перенесите public из первой позиции search_path для прикладных ролей. Для критичных вызовов указывайте схему явно.";
            }
            else if (item.Result.Contains("присутствует", StringComparison.OrdinalIgnoreCase))
            {
                status = "Схема public присутствует в search_path.";
                found = "Схема public включена в путь поиска объектов PostgreSQL.";
                risks = "Наличие public в пути поиска является потенциальным фактором риска и может повлиять на безопасность поиска объектов.";
                recommendation = "Ограничьте использование public в search_path прикладных ролей и перенесите рабочие объекты в выделенные схемы.";
            }
            else
            {
                status = "Конфигурация search_path не содержит признаков повышенного риска.";
                found = "Схема public не участвует в search_path текущей сессии.";
                risks = "Потенциальные факторы риска, связанные с public в search_path, не выявлены.";
                recommendation = "Сохраните текущую конфигурацию и контролируйте изменения search_path для прикладных ролей.";
            }

            ShowRiskReport(
                item,
                "search_path",
                status,
                found,
                item.Details,
                risks,
                recommendation
            );
        }

        private void ShowSecurityDefinerDetails(AnalysisResult item)
        {
            if (item.Score == 0)
            {
                ShowRiskReport(
                    item,
                    "SECURITY DEFINER функции",
                    item.Result,
                    item.Result,
                    string.IsNullOrWhiteSpace(item.Details)
                        ? "Подробности не обнаружены."
                        : item.Details,
                    "Функций с повышенным риском по данному критерию не выявлено.",
                    "Дополнительные меры по SECURITY DEFINER в рамках текущего критерия не требуются."
                );
                return;
            }

            BeginSummaryContent(includeBackLink: true);

            AppendTitle("SECURITY DEFINER", GetSeverityColor(item.Score));

            AppendSection("Описание");
            AppendText(item.Result);

            AppendSection("Найдено");
            AppendText(item.Result);

            AppendSection("SECURITY DEFINER функции");
            AppendText(GetSecurityDefinerSectionText(
                item,
                includeMissingSearchPath: false
            ));

            AppendSection("SECURITY DEFINER без фиксированного search_path");
            AppendText(GetSecurityDefinerSectionText(
                item,
                includeMissingSearchPath: true
            ));

            AppendSection("Возможные риски");
            AppendText("SECURITY DEFINER выполняется с правами владельца. При ошибках в логике, широком EXECUTE или нефиксированном search_path возможно выполнение непредусмотренных операций.");

            AppendSection("Рекомендация");
            AppendText("Сократите количество SECURITY DEFINER функций, оставьте EXECUTE только нужным ролям и задайте безопасный фиксированный search_path.");

            AppendSeparator();

            AppendSection("Итог");
            AppendText($"Баллы риска: {item.Score}");
            ScrollSummaryToTop();
        }

        private void ShowSecurityDefinerSearchPathDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "SECURITY DEFINER без фиксированного search_path",
                item.Result,
                item.Result,
                string.IsNullOrWhiteSpace(item.Details)
                    ? "Подробности не обнаружены."
                    : item.Details,
                item.Score > 0
                    ? "Если SECURITY DEFINER функция не фиксирует search_path, она может выбрать объект из неожиданной схемы и выполниться небезопасно."
                    : "Для проверенного набора функций признак незафиксированного search_path не выявлен.",
                item.Score > 0
                    ? "Для каждой SECURITY DEFINER функции задайте безопасный фиксированный search_path и проверьте, что вызываются только ожидаемые объекты."
                    : "Дополнительная корректировка search_path по этому критерию не требуется."
            );
        }

        private void ShowSchemaStructureDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                "Структура схем",
                item.Score > 0
                    ? "Выявлена архитектура с единственной схемой public."
                    : "Опасные признаки по критерию структуры схем не обнаружены.",
                item.Result,
                item.Details,
                item.Score > 0
                    ? "Единая рабочая схема public усложняет изоляцию объектов и контроль доступа между ролями и модулями приложения."
                    : "Конфигурация пользовательских схем не указывает на риск единственной рабочей схемы public.",
                item.Score > 0
                    ? "Разделите объекты по пользовательским схемам, ограничьте привилегии PUBLIC и закрепите правила создания/владения объектами."
                    : "Специальные изменения структуры схем по этому критерию не требуются."
            );
        }

        private void ShowDefaultDetails(AnalysisResult item)
        {
            ShowRiskReport(
                item,
                item.Criterion,
                item.Score > 0
                    ? "По выбранному критерию зафиксированы признаки, влияющие на безопасность схем PostgreSQL."
                    : "Опасные признаки по выбранному критерию не обнаружены.",
                item.Count > 0 ? $"{item.Count} элементов" : "Не обнаружено",
                item.Details,
                item.Score > 0
                    ? "Этот критерий влияет на общую оценку безопасности схем и прав доступа."
                    : "По данному критерию отклонения не выявлены.",
                item.Score > 0
                    ? "Проверьте настройки в соответствии с принципом минимальных привилегий."
                    : "Дополнительные действия по этому критерию не требуются."
            );
        }

        private void ShowRiskReport(
            AnalysisResult item,
            string title,
            string status,
            string found,
            string details,
            string whyItMatters,
            string recommendation)
        {
            BeginSummaryContent(includeBackLink: true);

            AppendTitle(title, GetSeverityColor(item.Score));

            AppendSection("Описание");
            AppendText(status);

            AppendSection("Найдено");
            AppendText(found);

            AppendSection("Подробности");
            AppendText(string.IsNullOrWhiteSpace(details)
                ? "Подробности не обнаружены."
                : details);

            AppendSection("Возможные риски");
            AppendText(whyItMatters);

            AppendSection("Рекомендация");
            AppendText(recommendation);

            AppendSeparator();

            AppendSection("Итог");
            AppendText($"Баллы риска: {item.Score}");
            ScrollSummaryToTop();
        }

        private string GetSecurityDefinerBlock(string details, bool includeMissingSearchPath)
        {
            if (string.IsNullOrWhiteSpace(details))
                return "Не обнаружено.";

            string[] blocks = details.Split(
                new[] { Environment.NewLine + Environment.NewLine },
                StringSplitOptions.RemoveEmptyEntries
            );

            var selected = blocks
                .Where(block =>
                {
                    bool isMissingSearchPath = block.Contains("Без фиксированного search_path");
                    return includeMissingSearchPath
                        ? isMissingSearchPath
                        : !isMissingSearchPath && !block.Contains("Фиксированный search_path настроен");
                })
                .Select(CleanupSecurityDefinerBlock)
                .Where(block => !string.IsNullOrWhiteSpace(block))
                .ToList();

            return selected.Count == 0
                ? "Не обнаружено."
                : string.Join(Environment.NewLine + Environment.NewLine, selected);
        }

        private string GetSecurityDefinerSectionText(
            AnalysisResult item,
            bool includeMissingSearchPath)
        {
            bool isMissingSearchPathCriterion =
                item.Criterion.Contains("без фиксированного");

            bool isOnlySecurityDefinerCriterion =
                item.Criterion == "SECURITY DEFINER функции";

            if (isMissingSearchPathCriterion)
            {
                return includeMissingSearchPath
                    ? item.Details
                    : "См. раздел «Без фиксированного search_path».";
            }

            if (isOnlySecurityDefinerCriterion)
            {
                return includeMissingSearchPath
                    ? "Для этой строки таблицы проверяется только наличие SECURITY DEFINER функций."
                    : item.Details;
            }

            return GetSecurityDefinerBlock(
                item.Details,
                includeMissingSearchPath
            );
        }

        private string CleanupSecurityDefinerBlock(string block)
        {
            string[] lines = block
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToArray();

            if (lines.Length <= 1)
                return string.Join(Environment.NewLine, lines);

            return string.Join(Environment.NewLine, lines.Skip(1));
        }

        private void AppendTitle(string text, Color color)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            txtSummary.SelectionColor = color;
            txtSummary.SelectionFont = new Font("Segoe UI Semibold", 15, FontStyle.Bold);
            txtSummary.AppendText(text + Environment.NewLine + Environment.NewLine);
            HideSummaryCaret();
        }

        private void AppendSection(string text)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            txtSummary.SelectionColor = Color.FromArgb(37, 99, 235);
            txtSummary.SelectionFont = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
            txtSummary.AppendText(text + Environment.NewLine);
            HideSummaryCaret();
        }

        private void AppendText(string text)
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            txtSummary.SelectionColor = Color.FromArgb(31, 41, 55);
            txtSummary.SelectionFont = new Font("Segoe UI", 10, FontStyle.Regular);
            txtSummary.AppendText(text + Environment.NewLine + Environment.NewLine + Environment.NewLine);
            HideSummaryCaret();
        }

        private void AppendSeparator()
        {
            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            txtSummary.SelectionColor = Color.FromArgb(203, 213, 225);
            txtSummary.SelectionFont = new Font("Segoe UI", 9, FontStyle.Regular);
            txtSummary.AppendText("────────────────────────────────────────" + Environment.NewLine + Environment.NewLine);
            HideSummaryCaret();
        }

        private void HideSummaryCaret()
        {
            if (txtSummary.IsHandleCreated)
                HideCaret(txtSummary.Handle);
        }

        private void ScrollSummaryToTop()
        {
            if (txtSummary.TextLength == 0)
                return;

            txtSummary.SelectionStart = 0;
            txtSummary.SelectionLength = 0;
            txtSummary.ScrollToCaret();
            HideSummaryCaret();
        }

        private void dgvChecks_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            ShowSelectedGridRowDetails();
        }

        private void dgvChecks_SelectionChanged(object? sender, EventArgs e)
        {
            ShowSelectedGridRowDetails();
        }

        private void ShowSelectedGridRowDetails()
        {
            if (_isInitialSummaryVisible || dgvChecks.CurrentRow == null)
                return;

            if (dgvChecks.CurrentRow.DataBoundItem is not AnalysisResult item)
                return;

            ShowDetails(item);
        }

        private void BeginSummaryContent(bool includeBackLink)
        {
            txtSummary.Clear();
            ResetSummaryInlineLink();
            txtSummary.Cursor = Cursors.Arrow;

            if (!includeBackLink || _lastResults.Count == 0)
                return;

            _summaryLinkStart = txtSummary.TextLength;
            txtSummary.SelectionAlignment = HorizontalAlignment.Left;
            txtSummary.SelectionColor = Color.RoyalBlue;
            txtSummary.SelectionFont = new Font("Segoe UI", 10, FontStyle.Underline);
            txtSummary.AppendText(SummaryLinkText);
            _summaryLinkLength = SummaryLinkText.Length;
            txtSummary.AppendText(Environment.NewLine + Environment.NewLine);
        }

        private void ResetSummaryInlineLink()
        {
            _summaryLinkStart = -1;
            _summaryLinkLength = 0;
        }

        private bool IsSummaryInlineLinkIndex(int charIndex)
        {
            return _summaryLinkStart >= 0 &&
                _summaryLinkLength > 0 &&
                charIndex >= _summaryLinkStart &&
                charIndex < _summaryLinkStart + _summaryLinkLength;
        }

        private void txtSummary_MouseMove(object? sender, MouseEventArgs e)
        {
            if (_summaryLinkStart < 0)
            {
                txtSummary.Cursor = Cursors.Arrow;
                return;
            }

            int index = txtSummary.GetCharIndexFromPosition(e.Location);
            txtSummary.Cursor = IsSummaryInlineLinkIndex(index)
                ? Cursors.Hand
                : Cursors.Arrow;
        }

        private void txtSummary_MouseDown(object? sender, MouseEventArgs e)
        {
            HideSummaryCaret();

            if (e.Button != MouseButtons.Left || _summaryLinkStart < 0)
                return;

            int index = txtSummary.GetCharIndexFromPosition(e.Location);

            if (!IsSummaryInlineLinkIndex(index))
                return;

            if (_lastResults.Count == 0)
                return;

            int riskScore = _lastResults.Sum(r => r.Score);
            string riskLevel = GetRiskLevel(riskScore);
            ShowGeneralSummary(_lastResults, riskLevel, riskScore);
        }

        private void txtSummary_MouseLeave(object? sender, EventArgs e)
        {
            txtSummary.Cursor = Cursors.Arrow;
        }

        private string FormatBooleanStatus(bool value)
        {
            return value ? "Да" : "Нет";
        }

        private void SetRiskColor(string riskLevel)
        {
            if (riskLevel == "Минимальный")
                lblRiskLevel.ForeColor = Color.FromArgb(187, 247, 208);
            else if (riskLevel == "Низкий")
                lblRiskLevel.ForeColor = Color.FromArgb(191, 219, 254);
            else if (riskLevel == "Средний")
                lblRiskLevel.ForeColor = Color.FromArgb(253, 230, 138);
            else if (riskLevel == "Высокий")
                lblRiskLevel.ForeColor = Color.FromArgb(254, 202, 202);
            else
                lblRiskLevel.ForeColor = Color.FromArgb(254, 178, 178);
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            _isBackButtonClicked = true;

            Owner?.Show();

            this.Close();
        }

        private void treeDatabase_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            if (e.Node == null)
                return;

            try
            {
                _isInitialSummaryVisible = false;
                picWelcomeShield.Visible = false;

                TreeNode node = e.Node;

                if (node.Parent == null)
                {
                    ShowTreeSectionInfo(
                        $"База данных: {node.Text}",
                        "Корневой узел структуры базы данных.",
                        "Раскройте раздел «Схемы», чтобы просмотреть пользовательские схемы и объекты внутри них."
                    );
                }
                else if (node.Text == "Схемы")
                {
                    ShowTreeSectionInfo(
                        "Схемы",
                        "Схемы группируют объекты базы данных и помогают разделять области ответственности.",
                        "Для анализа безопасности важны владелец схемы, публичный доступ и право CREATE."
                    );
                }
                else if (node.Text == "Таблицы")
                {
                    ShowTreeSectionInfo(
                        "Таблицы",
                        "Таблицы являются основными объектами хранения данных внутри выбранной схемы.",
                        "Выберите конкретную таблицу, чтобы увидеть владельца и количество столбцов."
                    );
                }
                else if (node.Text == "Представления")
                {
                    ShowTreeSectionInfo(
                        "Представления",
                        "Представления являются объектами схемы и могут скрывать сложные запросы за именованным объектом.",
                        "Выберите конкретное представление, чтобы увидеть его расположение."
                    );
                }
                else if (node.Text == "Последовательности")
                {
                    ShowTreeSectionInfo(
                        "Последовательности",
                        "Последовательности генерируют числовые значения и обычно используются для идентификаторов.",
                        "Выберите конкретную последовательность, чтобы увидеть схему, в которой она находится."
                    );
                }
                else if (node.Text == "Функции")
                {
                    ShowTreeSectionInfo(
                        "Функции",
                        "Функции могут выполнять бизнес-логику и иметь отдельные права выполнения.",
                        "Для безопасности особенно важны SECURITY DEFINER, EXECUTE для PUBLIC и фиксированный search_path."
                    );
                }
                else if (node.Parent?.Text == "Схемы")
                {
                    ShowSchemaInfo(node.Text);
                }
                else if (node.Parent?.Text == "Таблицы")
                {
                    string schema = node.Parent.Parent.Text;
                    ShowTableInfo(schema, node.Text);
                }
                else if (node.Parent?.Text == "Представления")
                {
                    string schema = node.Parent.Parent.Text;
                    ShowViewInfo(schema, node.Text);
                }
                else if (node.Parent?.Text == "Последовательности")
                {
                    string schema = node.Parent.Parent.Text;
                    ShowSequenceInfo(schema, node.Text);
                }
                else if (node.Parent?.Text == "Функции")
                {
                    string schema = node.Parent.Parent.Text;
                    ShowFunctionInfo(schema, node.Text);
                }
            }
            catch (Exception ex)
            {
                BeginSummaryContent(includeBackLink: _lastResults.Count > 0);
                AppendTitle("Ошибка загрузки сведений", Color.Firebrick);
                AppendSection("Описание");
                AppendText(ex.Message);
            }
        }

        private void ShowTreeSectionInfo(string title, string description, string hint)
        {
            BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

            AppendTitle(title, Color.FromArgb(30, 86, 160));

            AppendSection("Описание");
            AppendText(description);

            AppendSection("Что можно посмотреть");
            AppendText(hint);
            ScrollSummaryToTop();
        }

        private void ShowSchemaInfo(string schema)
        {
            var info = _databaseService.GetSchemaInfo(schema);

            if (info != null)
            {
                BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

                AppendTitle($"Схема: {schema}", Color.FromArgb(30, 86, 160));

                AppendSection("Описание");
                AppendText("Схема является логическим контейнером объектов базы данных и границей для управления доступом.");

                AppendSection("Расположение");
                AppendText($"Имя схемы: {schema}");

                AppendSection("Владелец");
                AppendText(info.Owner);

                AppendSection("Общий доступ к схеме");
                AppendText(FormatBooleanStatus(info.PublicUsage));

                AppendSection("Создание объектов для всех пользователей");
                AppendText(FormatBooleanStatus(info.PublicCreate));

                List<string> risks = new List<string>();
                List<string> recommendations = new List<string>();

                if (info.PublicUsage)
                {
                    risks.Add("Для роли PUBLIC разрешён USAGE, поэтому обращаться к объектам схемы может широкий круг пользователей.");
                    recommendations.Add("Ограничьте USAGE для PUBLIC и выдавайте доступ только тем ролям, которым он действительно нужен.");
                }

                if (info.PublicCreate)
                {
                    risks.Add("Для роли PUBLIC разрешён CREATE, поэтому в схеме могут создаваться новые объекты без явного контроля прикладных ролей.");
                    recommendations.Add("Отзовите CREATE у PUBLIC и оставьте создание объектов только административным ролям или ролям миграций.");
                }

                if (info.OwnerIsSuperuser)
                {
                    risks.Add("Владельцем схемы является суперпользователь, что повышает риск избыточных привилегий при сопровождении объектов.");
                    recommendations.Add("Назначьте владельцем отдельную роль без прав суперпользователя и используйте суперпользователя только для администрирования.");
                }

                if (risks.Count > 0)
                {
                    AppendSection("Возможные риски");
                    AppendText(string.Join(Environment.NewLine, risks.Select(x => $"• {x}")));

                    AppendSection("Рекомендации");
                    AppendText(string.Join(Environment.NewLine, recommendations.Distinct().Select(x => $"• {x}")));
                }
                else
                {
                    AppendSection("Оценка");
                    AppendText("Опасные признаки для выбранной схемы не обнаружены: публичный доступ и создание объектов ограничены, владелец не является суперпользователем.");
                }

                ScrollSummaryToTop();
            }
        }

        private void ShowTableInfo(string schema, string table)
        {
            var info = _databaseService.GetTableInfo(schema, table);

            if (info != null)
            {
                BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

                AppendTitle($"Таблица: {table}", Color.FromArgb(30, 86, 160));

                AppendSection("Описание");
                AppendText("Таблица хранит прикладные данные и является критичным объектом с точки зрения целостности и прав доступа.");

                AppendSection("Тип объекта");
                AppendText("Таблица");

                AppendSection("Схема");
                AppendText(schema);

                AppendSection("Имя объекта");
                AppendText(table);

                AppendSection("Владелец");
                AppendText(info.Owner);

                AppendSection("Количество столбцов");
                AppendText(info.ColumnCount.ToString());

                AppendSection("Значение для анализа");
                AppendText("Для данного типа объекта в отчёте учитывается участие в критерии дубликатов между схемами.");

                if (IsTableInDuplicates(table, schema))
                {
                    AppendSection("Возможные риски");
                    AppendText("Таблица участвует в критерии дубликатов таблиц. При обращении без явного указания схемы может быть выбрана не та таблица.");

                    AppendSection("Рекомендации");
                    AppendText("Явно указывайте имя схемы в SQL-запросах к критичным объектам и рассмотрите унификацию именования таблиц.");
                }
                else
                {
                    AppendSection("Оценка");
                    AppendText("Признаков влияния на безопасность схем PostgreSQL для выбранной таблицы не обнаружено.");
                }
                ScrollSummaryToTop();
            }
        }

        private void ShowViewInfo(string schema, string view)
        {
            string? viewSchema = _databaseService.GetViewInfo(schema, view);

            if (viewSchema == null)
                return;

            BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

            AppendTitle($"Представление: {view}", Color.FromArgb(30, 86, 160));

            AppendSection("Описание");
            AppendText("Представление предоставляет именованный доступ к результату запроса и часто используется как слой абстракции.");

            AppendSection("Тип объекта");
            AppendText("Представление");

            AppendSection("Схема");
            AppendText(viewSchema);

            AppendSection("Имя объекта");
            AppendText(view);

            AppendSection("Оценка");
            AppendText("Для выбранного представления отдельные риски по критериям дубликатов не рассчитываются.");
            ScrollSummaryToTop();
        }

        private void ShowSequenceInfo(string schema, string sequence)
        {
            string? sequenceSchema = _databaseService.GetSequenceInfo(schema, sequence);

            if (sequenceSchema == null)
                return;

            BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

            AppendTitle($"Последовательность: {sequence}", Color.FromArgb(30, 86, 160));

            AppendSection("Описание");
            AppendText("Последовательность генерирует числовые значения и обычно участвует в формировании идентификаторов.");

            AppendSection("Тип объекта");
            AppendText("Последовательность");

            AppendSection("Схема");
            AppendText(sequenceSchema);

            AppendSection("Имя объекта");
            AppendText(sequence);

            AppendSection("Оценка");
            AppendText("Для выбранной последовательности отдельные риски по критериям дубликатов не рассчитываются.");
            ScrollSummaryToTop();
        }

        private void ShowFunctionInfo(string schema, string function)
        {
            var info = _databaseService.GetFunctionInfo(schema, function);

            if (info != null)
            {
                BeginSummaryContent(includeBackLink: _lastResults.Count > 0);

                AppendTitle($"Функция: {function}()", Color.FromArgb(30, 86, 160));

                AppendSection("Описание");
                AppendText("Функция проверяется по критериям SECURITY DEFINER, fixed search_path и EXECUTE для PUBLIC.");

                AppendSection("Тип объекта");
                AppendText("Функция");

                AppendSection("Схема");
                AppendText(schema);

                AppendSection("Имя объекта");
                AppendText($"{function}()");

                AppendSection("Владелец");
                AppendText(info.Owner);

                AppendSection("Выполнение с правами владельца");
                AppendText(FormatBooleanStatus(info.SecurityDefiner));

                AppendSection("Выполнение для всех пользователей");
                AppendText(FormatBooleanStatus(info.PublicExecute));

                AppendSection("Фиксированный путь поиска");
                AppendText(FormatBooleanStatus(info.FixedSearchPath));

                List<string> risks = new List<string>();
                List<string> recommendations = new List<string>();

                if (info.SecurityDefiner)
                {
                    risks.Add("Функция выполняется в режиме SECURITY DEFINER, поэтому работает с правами владельца.");
                    recommendations.Add("Проверьте необходимость SECURITY DEFINER и оставьте режим только для строго необходимых функций.");
                }

                if (info.SecurityDefiner && !info.FixedSearchPath)
                {
                    risks.Add("Для SECURITY DEFINER функции не задан фиксированный search_path, что может повлиять на безопасность разрешения имён объектов.");
                    recommendations.Add("Задайте безопасный фиксированный search_path для функции и проверьте обращения к объектам без явного указания схемы.");
                }

                if (info.PublicExecute)
                {
                    risks.Add("Функция доступна для EXECUTE роли PUBLIC, поэтому её может вызывать широкий круг пользователей.");
                    recommendations.Add("Отзовите EXECUTE у PUBLIC и выдавайте право выполнения только целевым ролям.");
                }

                if (IsFunctionInDuplicates(function, schema))
                {
                    risks.Add("Функция участвует в критерии дубликатов функций, поэтому при вызове без схемы может быть выбрана одноимённая функция из другой схемы.");
                    recommendations.Add("Явно указывайте схему при вызове критичных функций и сократите количество одноимённых функций в разных схемах.");
                }

                if (risks.Count > 0)
                {
                    AppendSection("Возможные риски");
                    AppendText(string.Join(Environment.NewLine, risks.Select(x => $"• {x}")));

                    AppendSection("Рекомендации");
                    AppendText(string.Join(Environment.NewLine, recommendations.Distinct().Select(x => $"• {x}")));
                }
                else
                {
                    AppendSection("Оценка");
                    AppendText("Функция не содержит признаков, влияющих на безопасность схем PostgreSQL.");
                }

                ScrollSummaryToTop();
            }
        }

        private bool IsTableInDuplicates(string tableName, string schemaName)
        {
            AnalysisResult? duplicates = _lastResults.FirstOrDefault(
                x => x.Criterion == "Дубликаты таблиц" && x.Score > 0
            );

            if (duplicates == null || string.IsNullOrWhiteSpace(duplicates.Details))
                return false;

            string details = duplicates.Details;

            return details.Contains(
                       $"Название таблицы: {tableName}",
                       StringComparison.OrdinalIgnoreCase) &&
                   details.Contains(
                       $"• {schemaName}",
                       StringComparison.OrdinalIgnoreCase);
        }

        private bool IsFunctionInDuplicates(string functionName, string schemaName)
        {
            AnalysisResult? duplicates = _lastResults.FirstOrDefault(
                x => x.Criterion == "Дубликаты функций" && x.Score > 0
            );

            if (duplicates == null || string.IsNullOrWhiteSpace(duplicates.Details))
                return false;

            string details = duplicates.Details;

            return details.Contains(
                       $"Название функции: {functionName}()",
                       StringComparison.OrdinalIgnoreCase) &&
                   details.Contains(
                       $"• {schemaName}",
                       StringComparison.OrdinalIgnoreCase);
        }
    }

 
}
