using Npgsql;
using System.Drawing;
using System.Runtime.Intrinsics.X86;
using System.Windows.Forms;
using System.Linq;

namespace analyzer
{
    public partial class FormConnect : Form
    {
        public FormConnect()
        {
            InitializeComponent();
            ConfigureConnectForm();
            LoadSavedConnectionData();
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (!ValidateConnectionInput())
                return;

            string connectionString =
                $"Host={cmbHost.Text};" +
                $"Port={cmbPort.Text};" +
                $"Database={cmbDatabase.Text};" +
                $"Username={cmbUser.Text};" +
                $"Password={txtPassword.Text};" +
                $"SSL Mode=Disable;";
            try
            {
                using (var connection = new NpgsqlConnection(connectionString))
                {
                    connection.Open();
                    SaveConnectionData();
                }

                FormAnalyze analyzeForm = new FormAnalyze(
                    connectionString,
                    cmbDatabase.Text,
                    cmbUser.Text
                );

                analyzeForm.Show(this);
                this.Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных." +
                    Environment.NewLine +
                    "Проверьте параметры подключения." +
                    Environment.NewLine +
                    Environment.NewLine +
                    ex.Message,
                    "Ошибка подключения",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void ConfigureConnectForm()
        {
            Font = new Font("Segoe UI", 10);
            groupConnection.Paint += groupConnection_Paint;
            Resize += FormConnect_Resize;
            CenterConnectionCard();
        }

        private void FormConnect_Resize(object? sender, EventArgs e)
        {
            CenterConnectionCard();
        }

        private void CenterConnectionCard()
        {
            groupConnection.Left = Math.Max(
                24,
                (ClientSize.Width - groupConnection.Width) / 2
            );

            groupConnection.Top = Math.Max(
                24,
                (ClientSize.Height - groupConnection.Height) / 2
            );
        }

        private void groupConnection_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.Clear(groupConnection.BackColor);

            using Pen borderPen = new Pen(Color.FromArgb(226, 232, 240));
            Rectangle border = new Rectangle(
                0,
                0,
                groupConnection.Width - 1,
                groupConnection.Height - 1
            );

            e.Graphics.DrawRectangle(borderPen, border);
        }

        private bool ValidateConnectionInput()
        {
            if (!string.IsNullOrWhiteSpace(cmbHost.Text) &&
                !string.IsNullOrWhiteSpace(cmbPort.Text) &&
                !string.IsNullOrWhiteSpace(cmbDatabase.Text) &&
                !string.IsNullOrWhiteSpace(cmbUser.Text))
            {
                if (string.IsNullOrWhiteSpace(txtPassword.Text))
                {
                    MessageBox.Show(
                        "Введите пароль.",
                        "Проверка параметров подключения",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );

                    return false;
                }

                return true;
            }

            MessageBox.Show(
                "Заполните все обязательные поля.",
                "Проверка параметров подключения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );

            return false;
        }

        private void LoadSavedConnectionData()
        {
            chkSaveConnection.Checked =
                Properties.Settings.Default.SaveConnection;

            LoadComboBoxData(
                cmbHost,
                Properties.Settings.Default.SavedHosts);

            LoadComboBoxData(
                cmbPort,
                Properties.Settings.Default.SavedPorts);

            LoadComboBoxData(
                cmbDatabase,
                Properties.Settings.Default.SavedDatabases);

            LoadComboBoxData(
                cmbUser,
                Properties.Settings.Default.SavedUsers);
        }

        private void LoadComboBoxData(
            ComboBox comboBox,
            string data)
        {
            comboBox.Items.Clear();

            if (string.IsNullOrWhiteSpace(data))
                return;

            string[] values = data.Split('|');

            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    comboBox.Items.Add(value);
                }
            }
        }

        private string AddValue(
            string existingData,
            string newValue)
        {
            if (string.IsNullOrWhiteSpace(newValue))
                return existingData;

            List<string> values = new List<string>();

            if (!string.IsNullOrWhiteSpace(existingData))
            {
                values = existingData.Split('|').ToList();
            }

            values.Remove(newValue);

            values.Insert(0, newValue);

            if (values.Count > 5)
            {
                values = values.Take(5).ToList();
            }

            return string.Join("|", values);
        }

        private void SaveConnectionData()
        {
            Properties.Settings.Default.SaveConnection =
                chkSaveConnection.Checked;

            if (!chkSaveConnection.Checked)
            {
                Properties.Settings.Default.Save();

                return;
            }

            Properties.Settings.Default.SavedHosts =
                AddValue(
                    Properties.Settings.Default.SavedHosts,
                    cmbHost.Text);

            Properties.Settings.Default.SavedPorts =
                AddValue(
                    Properties.Settings.Default.SavedPorts,
                    cmbPort.Text);

            Properties.Settings.Default.SavedDatabases =
                AddValue(
                    Properties.Settings.Default.SavedDatabases,
                    cmbDatabase.Text);

            Properties.Settings.Default.SavedUsers =
                AddValue(
                    Properties.Settings.Default.SavedUsers,
                    cmbUser.Text);

            Properties.Settings.Default.Save();
        }
    }
    
}
   
