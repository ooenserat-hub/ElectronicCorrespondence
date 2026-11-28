using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    public sealed class CorrespondenceForm : Form
    {
        private readonly CorrespondenceEngine engine;
        private readonly TextBox numberText;
        private readonly TextBox subjectText;
        private readonly TextBox senderText;
        private readonly TextBox recipientText;
        private readonly TextBox descriptionText;
        private readonly ComboBox typeCombo;
        private readonly ComboBox priorityCombo;
        private readonly ComboBox statusCombo;

        public CorrespondenceForm(CorrespondenceEngine engine)
        {
            this.engine = engine;
            Text = "مراسلة جديدة";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            ClientSize = new Size(650, 520);
            StartPosition = FormStartPosition.CenterParent;

            Controls.Add(CreateLabel("رقم المراسلة", 550, 24));
            numberText = CreateTextBox(250, 20); Controls.Add(numberText);
            Controls.Add(CreateLabel("الموضوع", 550, 64));
            subjectText = CreateTextBox(250, 60); Controls.Add(subjectText);
            Controls.Add(CreateLabel("المرسل", 550, 104));
            senderText = CreateTextBox(250, 100); Controls.Add(senderText);
            Controls.Add(CreateLabel("المستلم", 550, 144));
            recipientText = CreateTextBox(250, 140); Controls.Add(recipientText);

            Controls.Add(CreateLabel("النوع", 550, 184));
            typeCombo = new ComboBox { Location = new Point(250, 180), Size = new Size(200, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            typeCombo.Items.AddRange(new object[] { "صادر", "وارد" }); typeCombo.SelectedIndex = 0; Controls.Add(typeCombo);

            Controls.Add(CreateLabel("الأولوية", 550, 224));
            priorityCombo = new ComboBox { Location = new Point(250, 220), Size = new Size(200, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            priorityCombo.Items.AddRange(new object[] { "عادي", "مهم", "عاجل" }); priorityCombo.SelectedIndex = 0; Controls.Add(priorityCombo);

            Controls.Add(CreateLabel("الحالة", 550, 264));
            statusCombo = new ComboBox { Location = new Point(250, 260), Size = new Size(200, 24), DropDownStyle = ComboBoxStyle.DropDownList }; Controls.Add(statusCombo);

            Controls.Add(CreateLabel("الوصف", 550, 304));
            descriptionText = CreateTextBox(250, 300, 200, 100, true); Controls.Add(descriptionText);

            var saveButton = new Button { Text = "حفظ المراسلة", Location = new Point(250, 420), Size = new Size(200, 40) };
            saveButton.Click += async (sender, e) => await SaveAsync(saveButton);
            Controls.Add(saveButton);

            Load += async (sender, e) => await LoadStatusesAsync();
        }

        private async Task LoadStatusesAsync()
        {
            IList<CorrespondenceStatus> statuses = await engine.GetStatusesAsync();
            statusCombo.Items.Clear();
            foreach (CorrespondenceStatus status in statuses) statusCombo.Items.Add(status);
            if (statusCombo.Items.Count > 0) statusCombo.SelectedIndex = 0;
        }

        private async Task SaveAsync(Button saveButton)
        {
            if (!(statusCombo.SelectedItem is CorrespondenceStatus status)) return;

            var record = new CorrespondenceRecord
            {
                Number = numberText.Text,
                Subject = subjectText.Text,
                Sender = senderText.Text,
                Recipient = recipientText.Text,
                Description = descriptionText.Text,
                Type = (CorrespondenceType)Enum.Parse(typeof(CorrespondenceType), typeCombo.SelectedItem.ToString()),
                Priority = (CorrespondencePriority)Enum.Parse(typeof(CorrespondencePriority), priorityCombo.SelectedItem.ToString()),
                StatusId = status.Id
            };

            saveButton.Enabled = false;
            OperationResult result = await engine.CreateAsync(record);
            saveButton.Enabled = true;
            if (!result.Succeeded)
            {
                MessageBox.Show(result.Message, "بيانات ناقصة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(result.Message, "تم الحفظ", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }

        private static TextBox CreateTextBox(int x, int y, int width = 200, int height = 24, bool multiline = false)
        {
            return new TextBox { Location = new Point(x, y), Size = new Size(width, height), Multiline = multiline, ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None };
        }

        private static Label CreateLabel(string text, int x, int y)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(90, 24), TextAlign = ContentAlignment.MiddleRight };
        }
    }
}
