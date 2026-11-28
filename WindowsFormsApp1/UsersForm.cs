using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Repositories;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    public sealed class UsersForm : Form
    {
        private readonly CorrespondenceEngine engine;
        private readonly DataGridView grid;
        private readonly TextBox nameText;
        private readonly TextBox emailText;
        private readonly ComboBox departmentCombo;
        private readonly CheckBox activeCheck;
        private readonly Button saveButton;
        private int selectedUserId;

        public UsersForm()
        {
            Text = "إدارة المستخدمين";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            ClientSize = new Size(850, 520);
            StartPosition = FormStartPosition.CenterParent;

            string connectionString = ConfigurationManager.ConnectionStrings["CorrespondenceDatabase"].ConnectionString;
            engine = new CorrespondenceEngine(new CorrespondenceRepository(connectionString));

            grid = new DataGridView
            {
                Location = new Point(20, 20), Size = new Size(510, 480),
                ReadOnly = true, AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            grid.SelectionChanged += GridSelectionChanged;
            Controls.Add(grid);

            Controls.Add(CreateLabel("الاسم", 790, 24));
            nameText = CreateTextBox(570, 20);
            Controls.Add(nameText);

            Controls.Add(CreateLabel("البريد", 790, 64));
            emailText = CreateTextBox(570, 60);
            Controls.Add(emailText);

            Controls.Add(CreateLabel("الإدارة", 790, 104));
            departmentCombo = new ComboBox { Location = new Point(570, 100), Size = new Size(200, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            Controls.Add(departmentCombo);

            activeCheck = new CheckBox { Text = "مستخدم نشط", Location = new Point(570, 140), Size = new Size(200, 24), Checked = true };
            Controls.Add(activeCheck);

            saveButton = new Button { Text = "حفظ المستخدم", Location = new Point(570, 180), Size = new Size(200, 40) };
            saveButton.Click += async (sender, e) => await SaveUserAsync();
            Controls.Add(saveButton);

            var newButton = new Button { Text = "مستخدم جديد", Location = new Point(570, 230), Size = new Size(200, 40) };
            newButton.Click += (sender, e) => ResetEditor();
            Controls.Add(newButton);

            Load += async (sender, e) => await LoadAsync();
        }

        private async Task LoadAsync()
        {
            IList<Department> departments = await engine.GetDepartmentsAsync();
            departmentCombo.Items.Clear();
            foreach (Department department in departments) departmentCombo.Items.Add(department);
            if (departmentCombo.Items.Count > 0) departmentCombo.SelectedIndex = 0;
            await LoadUsersAsync();
        }

        private async Task LoadUsersAsync()
        {
            IList<UserRecord> users = await engine.GetUsersAsync();
            grid.DataSource = users;
        }

        private async Task SaveUserAsync()
        {
            if (string.IsNullOrWhiteSpace(nameText.Text) || !(departmentCombo.SelectedItem is Department department))
            {
                MessageBox.Show("يرجى إدخال الاسم واختيار الإدارة.", "بيانات ناقصة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            saveButton.Enabled = false;
            try
            {
                await engine.SaveUserAsync(new UserRecord
                {
                    Id = selectedUserId,
                    FullName = nameText.Text.Trim(),
                    Email = emailText.Text.Trim(),
                    DepartmentId = department.Id,
                    IsActive = activeCheck.Checked
                });
                await LoadUsersAsync();
                ResetEditor();
                MessageBox.Show("تم حفظ المستخدم بنجاح.", "المستخدمون", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show("تعذر حفظ المستخدم: " + exception.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                saveButton.Enabled = true;
            }
        }

        private void GridSelectionChanged(object sender, EventArgs e)
        {
            if (!(grid.CurrentRow?.DataBoundItem is UserRecord user)) return;
            selectedUserId = user.Id;
            nameText.Text = user.FullName;
            emailText.Text = user.Email;
            activeCheck.Checked = user.IsActive;
            for (int i = 0; i < departmentCombo.Items.Count; i++)
            {
                if (departmentCombo.Items[i] is Department department && department.Id == user.DepartmentId)
                {
                    departmentCombo.SelectedIndex = i;
                    break;
                }
            }
        }

        private void ResetEditor()
        {
            selectedUserId = 0;
            nameText.Clear();
            emailText.Clear();
            activeCheck.Checked = true;
            if (departmentCombo.Items.Count > 0) departmentCombo.SelectedIndex = 0;
        }

        private static TextBox CreateTextBox(int x, int y)
        {
            return new TextBox { Location = new Point(x, y), Size = new Size(200, 24) };
        }

        private static Label CreateLabel(string text, int x, int y)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(60, 24), TextAlign = ContentAlignment.MiddleRight };
        }
    }
}
