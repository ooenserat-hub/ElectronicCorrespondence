using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Repositories;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        private readonly CorrespondenceEngine engine;
        private TextBox numberText;
        private TextBox subjectText;
        private TextBox senderText;
        private TextBox recipientText;
        private TextBox descriptionText;
        private ComboBox typeCombo;
        private ComboBox priorityCombo;
        private ComboBox statusCombo;
        private Button addButton;
        private DataGridView correspondenceGrid;

        public Form1()
        {
            InitializeComponent();

            string connectionString = ConfigurationManager.ConnectionStrings["CorrespondenceDatabase"].ConnectionString;
            engine = new CorrespondenceEngine(new CorrespondenceRepository(connectionString));

            addButton.Enabled = false;
            this.Load += async (sender, e) => await InitializeFormAsync();
        }

        private void InitializeComponent()
        {
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Text = "نظام المراسلات الإلكترونية";
            ClientSize = new Size(1100, 650);
            StartPosition = FormStartPosition.CenterScreen;

            numberText = CreateTextBox(650, 18, 300);
            subjectText = CreateTextBox(650, 53, 300);
            senderText = CreateTextBox(650, 88, 300);
            recipientText = CreateTextBox(650, 123, 300);

            typeCombo = CreateComboBox(650, 158, 300, "صادر", "وارد");
            priorityCombo = CreateComboBox(650, 193, 300, "عادي", "مهم", "عاجل");
            statusCombo = CreateComboBox(650, 228, 300);

            descriptionText = CreateTextBox(650, 263, 300, 95, true);

            addButton = new Button
            {
                Text = "حفظ المراسلة",
                Location = new Point(650, 370),
                Size = new Size(300, 40)
            };
            addButton.Click += AddCorrespondence;

            correspondenceGrid = new DataGridView
            {
                Location = new Point(20, 20),
                Size = new Size(620, 390),
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            Controls.Add(CreateLabel("رقم المراسلة", 1010, 20));
            Controls.Add(numberText);
            Controls.Add(CreateLabel("الموضوع", 1010, 55));
            Controls.Add(subjectText);
            Controls.Add(CreateLabel("المرسل", 1010, 90));
            Controls.Add(senderText);
            Controls.Add(CreateLabel("المستلم", 1010, 125));
            Controls.Add(recipientText);
            Controls.Add(CreateLabel("النوع", 1010, 160));
            Controls.Add(typeCombo);
            Controls.Add(CreateLabel("الأولوية", 1010, 195));
            Controls.Add(priorityCombo);
            Controls.Add(CreateLabel("الحالة", 1010, 230));
            Controls.Add(statusCombo);
            Controls.Add(CreateLabel("الوصف", 1010, 265));
            Controls.Add(descriptionText);
            Controls.Add(addButton);
            Controls.Add(correspondenceGrid);
        }

        private static TextBox CreateTextBox(int x, int y, int width, int height = 24, bool multiline = false)
        {
            return new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                Multiline = multiline,
                ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None
            };
        }

        private static ComboBox CreateComboBox(int x, int y, int width, params string[] items)
        {
            var comboBox = new ComboBox
            {
                Location = new Point(x, y),
                Size = new Size(width, 24),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            comboBox.Items.AddRange(items);
            if (items.Length > 0)
            {
                comboBox.SelectedIndex = 0;
            }
            return comboBox;
        }

        private static Label CreateLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(80, 24),
                TextAlign = ContentAlignment.MiddleRight
            };
        }

        private async Task InitializeFormAsync()
        {
            try
            {
                await engine.InitializeAsync();
                await LoadStatusesAsync();
                await LoadCorrespondencesAsync();
            }
            catch (Exception exception)
            {
                addButton.Enabled = false;
                MessageBox.Show("تعذر الاتصال بقاعدة البيانات: " + exception.Message,
                    "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadStatusesAsync()
        {
            IList<CorrespondenceStatus> statuses = await engine.GetStatusesAsync();
            statusCombo.Items.Clear();
            foreach (CorrespondenceStatus status in statuses)
            {
                statusCombo.Items.Add(status);
            }

            if (statusCombo.Items.Count > 0)
            {
                statusCombo.SelectedIndex = 0;
                addButton.Enabled = true;
            }
        }

        private async Task LoadCorrespondencesAsync()
        {
            DataTable correspondences = await engine.GetCorrespondencesAsync();
            correspondenceGrid.DataSource = correspondences;
        }

        private async void AddCorrespondence(object sender, EventArgs e)
        {
            if (!(statusCombo.SelectedItem is CorrespondenceStatus status))
            {
                MessageBox.Show("يرجى اختيار الحالة.", "بيانات ناقصة",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var record = new CorrespondenceRecord
            {
                Number = numberText.Text,
                Subject = subjectText.Text,
                Description = descriptionText.Text,
                Sender = senderText.Text,
                Recipient = recipientText.Text,
                Type = (CorrespondenceType)Enum.Parse(typeof(CorrespondenceType), typeCombo.SelectedItem.ToString()),
                Priority = (CorrespondencePriority)Enum.Parse(typeof(CorrespondencePriority), priorityCombo.SelectedItem.ToString()),
                StatusId = status.Id
            };

            addButton.Enabled = false;
            OperationResult result = await engine.CreateAsync(record);
            addButton.Enabled = true;
            if (!result.Succeeded)
            {
                MessageBox.Show(result.Message, "خطأ في البيانات",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            numberText.Clear();
            subjectText.Clear();
            senderText.Clear();
            recipientText.Clear();
            descriptionText.Clear();
            await LoadCorrespondencesAsync();
            MessageBox.Show(result.Message, "تم الحفظ",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
