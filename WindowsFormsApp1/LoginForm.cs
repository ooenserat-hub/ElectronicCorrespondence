using System;
using System.Configuration;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Repositories;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    public sealed class LoginForm : Form
    {
        private readonly CorrespondenceEngine engine;
        private readonly TextBox emailText;
        private readonly TextBox passwordText;
        private readonly Button loginButton;

        public UserRecord LoggedUser { get; private set; }

        public LoginForm()
        {
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Text = "تسجيل الدخول - نظام المراسلات";
            ClientSize = new Size(420, 300);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            string connectionString = ConfigurationManager.ConnectionStrings["CorrespondenceDatabase"].ConnectionString;
            engine = new CorrespondenceEngine(new CorrespondenceRepository(connectionString));

            Controls.Add(CreateLabel("البريد الإلكتروني", 250, 55));
            emailText = CreateTextBox(55, 52, 250);
            Controls.Add(emailText);

            Controls.Add(CreateLabel("كلمة المرور", 250, 105));
            passwordText = CreateTextBox(55, 102, 250);
            passwordText.PasswordChar = '*';
            Controls.Add(passwordText);

            loginButton = new Button { Text = "دخول", Location = new Point(55, 160), Size = new Size(250, 42) };
            loginButton.Click += async (sender, e) => await LoginAsync();
            Controls.Add(loginButton);

            AcceptButton = loginButton;
            Load += async (sender, e) =>
            {
                try
                {
                    await engine.InitializeAsync();
                }
                catch (Exception exception)
                {
                    loginButton.Enabled = false;
                    MessageBox.Show("تعذر تهيئة قاعدة البيانات: " + exception.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
        }

        private async Task LoginAsync()
        {
            loginButton.Enabled = false;
            try
            {
                UserRecord user = await engine.AuthenticateAsync(emailText.Text, passwordText.Text);
                if (user == null)
                {
                    MessageBox.Show("بيانات الدخول غير صحيحة أو المستخدم غير مفعل.", "تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    passwordText.Clear();
                    passwordText.Focus();
                    return;
                }

                LoggedUser = user;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception exception)
            {
                MessageBox.Show("تعذر الاتصال بقاعدة البيانات: " + exception.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                loginButton.Enabled = true;
            }
        }

        private static TextBox CreateTextBox(int x, int y, int width)
        {
            return new TextBox { Location = new Point(x, y), Size = new Size(width, 24) };
        }

        private static Label CreateLabel(string text, int x, int y)
        {
            return new Label { Text = text, Location = new Point(x, y), Size = new Size(100, 24), TextAlign = ContentAlignment.MiddleRight };
        }
    }
}
