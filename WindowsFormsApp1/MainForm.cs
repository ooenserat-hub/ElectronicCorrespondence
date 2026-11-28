using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Repositories;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    public sealed class MainForm : Form
    {
        private readonly CorrespondenceEngine engine;
        private readonly UserRecord currentUser;
        private readonly TextBox searchText;
        private readonly ComboBox filterStatus;
        private readonly ComboBox statusCombo;
        private readonly DataGridView grid;
        private readonly Label summaryLabel;

        public MainForm(UserRecord user)
        {
            currentUser = user;
            Text = "نظام المراسلات الإلكترونية - " + user.FullName;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            WindowState = FormWindowState.Maximized;

            string connectionString = ConfigurationManager.ConnectionStrings["CorrespondenceDatabase"].ConnectionString;
            engine = new CorrespondenceEngine(new CorrespondenceRepository(connectionString));

            var header = new Panel { Dock = DockStyle.Top, Height = 70, BackColor = Color.FromArgb(31, 78, 121) };
            var title = new Label { Text = "نظام المراسلات الإلكترونية", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 16, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            header.Controls.Add(title);
            Controls.Add(header);

            var sidebar = new Panel { Dock = DockStyle.Right, Width = 180, BackColor = Color.FromArgb(238, 243, 248) };
            sidebar.Controls.Add(CreateMenuButton("المراسلات", 20, async (sender, e) => await LoadGridAsync()));
            var usersButton = CreateMenuButton("المستخدمون", 70, (sender, e) => new UsersForm().ShowDialog(this));
            sidebar.Controls.Add(usersButton);
            sidebar.Controls.Add(CreateMenuButton("تحديث لوحة البيانات", 120, async (sender, e) => await LoadSummaryAsync()));
            Controls.Add(sidebar);

            summaryLabel = new Label { Location = new Point(20, 90), Size = new Size(800, 60), Font = new Font("Segoe UI", 12, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            Controls.Add(summaryLabel);

            searchText = new TextBox { Location = new Point(650, 160), Size = new Size(300, 26) };
            Controls.Add(searchText);
            filterStatus = new ComboBox { Location = new Point(500, 160), Size = new Size(140, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            filterStatus.Items.Add(new CorrespondenceStatus(0, "كل الحالات"));
            Controls.Add(filterStatus);

            var searchButton = new Button { Text = "بحث", Location = new Point(400, 158), Size = new Size(90, 30) };
            searchButton.Click += async (sender, e) => await LoadGridAsync();
            Controls.Add(searchButton);

            grid = new DataGridView
            {
                Location = new Point(20, 205), Size = new Size(970, 280),
                AllowUserToAddRows = false, ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(grid);

            statusCombo = new ComboBox { Location = new Point(850, 495), Size = new Size(140, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            Controls.Add(statusCombo);

            var statusButton = new Button { Text = "تحديث الحالة", Location = new Point(730, 493), Size = new Size(110, 30) };
            statusButton.Click += async (sender, e) => await UpdateStatusAsync();
            Controls.Add(statusButton);

            var attachButton = new Button { Text = "إضافة مرفق", Location = new Point(610, 493), Size = new Size(110, 30) };
            attachButton.Click += async (sender, e) => await AddAttachmentAsync();
            Controls.Add(attachButton);

            var logButton = new Button { Text = "سجل الإجراءات", Location = new Point(490, 493), Size = new Size(110, 30) };
            logButton.Click += async (sender, e) => await ShowLogsAsync();
            Controls.Add(logButton);

            var newButton = new Button { Text = "مراسلة جديدة", Location = new Point(370, 493), Size = new Size(110, 30) };
            newButton.Click += async (sender, e) =>
            {
                using (var form = new CorrespondenceForm(engine))
                {
                    if (form.ShowDialog(this) == DialogResult.OK)
                    {
                        await LoadGridAsync();
                        await LoadSummaryAsync();
                    }
                }
            };
            Controls.Add(newButton);

            Load += async (sender, e) =>
            {
                try
                {
                    await engine.InitializeAsync();
                    await LoadStatusesAsync();
                    await LoadSummaryAsync();
                    await LoadGridAsync();
                }
                catch (Exception exception)
                {
                    MessageBox.Show("تعذر تحميل بيانات النظام: " + exception.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }

        private async Task LoadStatusesAsync()
        {
            IList<CorrespondenceStatus> statuses = await engine.GetStatusesAsync();
            filterStatus.Items.Clear();
            filterStatus.Items.Add(new CorrespondenceStatus(0, "كل الحالات"));
            statusCombo.Items.Clear();
            foreach (CorrespondenceStatus status in statuses)
            {
                filterStatus.Items.Add(status);
                statusCombo.Items.Add(status);
            }
            filterStatus.SelectedIndex = 0;
            if (statusCombo.Items.Count > 0) statusCombo.SelectedIndex = 0;
        }

        private async Task LoadSummaryAsync()
        {
            DashboardSummary summary = await engine.GetDashboardSummaryAsync();
            summaryLabel.Text = string.Format("الإجمالي: {0}   |   جديد: {1}   |   قيد الإجراء: {2}   |   مكتمل: {3}", summary.Total, summary.NewCount, summary.InProgressCount, summary.CompletedCount);
        }

        private async Task LoadGridAsync()
        {
            int statusId = filterStatus.SelectedItem is CorrespondenceStatus status ? status.Id : 0;
            DataTable table = await engine.SearchCorrespondencesAsync(searchText.Text, statusId);
            grid.DataSource = table;
            if (grid.Columns.Contains("CorrespondenceId")) grid.Columns["CorrespondenceId"].Visible = false;
        }

        private async Task UpdateStatusAsync()
        {
            if (grid.CurrentRow == null || !(statusCombo.SelectedItem is CorrespondenceStatus status)) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["CorrespondenceId"].Value);
            await engine.UpdateStatusAsync(id, status.Id);
            await LoadGridAsync();
            await LoadSummaryAsync();
        }

        private async Task AddAttachmentAsync()
        {
            if (grid.CurrentRow == null) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["CorrespondenceId"].Value);
            using (var dialog = new OpenFileDialog { Title = "اختيار مرفق", Multiselect = false, CheckFileExists = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                await engine.AddAttachmentAsync(id, Path.GetFileName(dialog.FileName), File.ReadAllBytes(dialog.FileName));
                MessageBox.Show("تم إضافة المرفق بنجاح.", "المرفقات", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async Task ShowLogsAsync()
        {
            if (grid.CurrentRow == null) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["CorrespondenceId"].Value);
            IList<CorrespondenceLog> logs = await engine.GetLogsAsync(id);
            IList<AttachmentRecord> attachments = await engine.GetAttachmentsAsync(id);
            var lines = new System.Text.StringBuilder();
            lines.AppendLine("سجل الإجراءات:");
            foreach (CorrespondenceLog log in logs) lines.AppendFormat("- {0}: {1} ({2:yyyy-MM-dd HH:mm})", log.ActionName, log.Details, log.PerformedAt).AppendLine();
            lines.AppendLine("المرفقات:");
            foreach (AttachmentRecord attachment in attachments) lines.AppendFormat("- {0} ({1:N0} بايت)", attachment.FileName, attachment.FileSizeBytes).AppendLine();
            if (attachments.Count == 0) lines.AppendLine("لا توجد مرفقات.");
            MessageBox.Show(lines.ToString(), "تفاصيل المراسلة", MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (attachments.Count > 0 && MessageBox.Show("هل تريد تنزيل أحد المرفقات؟", "تنزيل مرفق", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                using (var dialog = new FolderBrowserDialog { Description = "اختر مجلد حفظ المرفقات" })
                {
                    if (dialog.ShowDialog(this) == DialogResult.OK)
                    {
                        foreach (AttachmentRecord attachment in attachments)
                        {
                            string destination = Path.Combine(dialog.SelectedPath, attachment.FileName);
                            await engine.SaveAttachmentAsync(attachment.Id, destination);
                        }
                        MessageBox.Show("تم تنزيل المرفقات في المجلد المحدد.", "تنزيل مرفق", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
        }

        private Button CreateMenuButton(string text, int y, EventHandler handler)
        {
            var button = new Button { Text = text, Location = new Point(20, y), Size = new Size(140, 40), FlatStyle = FlatStyle.Flat };
            button.Click += handler;
            return button;
        }

    }
}
