using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Entities;
using trpolab.Logging;

namespace trpolab.Forms
{
    // ===== ФОРМЫ АВТОРИЗАЦИИ =====
    public class LoginForm : Form
    {
        private TextBox loginBox, passBox;
        private Label errorLbl;
        public User? AuthUser { get; private set; }

        public LoginForm()
        {
            this.Text = "Авторизация - TRPOLAB";
            this.Width = 350;
            this.Height = 250;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            Label l1 = new Label { Text = "Логин:", Left = 20, Top = 30, Width = 80 };
            loginBox = new TextBox { Left = 110, Top = 27, Width = 190 };

            Label l2 = new Label { Text = "Пароль:", Left = 20, Top = 70, Width = 80 };
            passBox = new TextBox { Left = 110, Top = 67, Width = 190, PasswordChar = '*' };

            Button okBtn = new Button { Text = "Войти", Left = 110, Top = 120, Width = 90 };
            Button cancelBtn = new Button { Text = "Отмена", Left = 210, Top = 120, Width = 90 };

            okBtn.Click += OkBtn_Click;
            cancelBtn.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            errorLbl = new Label { Text = "", ForeColor = System.Drawing.Color.Red, Left = 20, Top = 170, Width = 300, Height = 40 };

            this.Controls.AddRange(new Control[] { l1, loginBox, l2, passBox, okBtn, cancelBtn, errorLbl });
            this.AcceptButton = okBtn;
        }

        private async void OkBtn_Click(object? sender, EventArgs e)
        {
            try
            {
                errorLbl.Text = "";
                string login = loginBox.Text.Trim();
                string pass = passBox.Text;

                if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
                {
                    errorLbl.Text = "Введите логин и пароль";
                    return;
                }

                // Perform authentication on a background thread to keep UI responsive
                var user = await Task.Run(() => DataRepository.AuthenticateUser(login, pass)).ConfigureAwait(true);

                if (user == null)
                {
                    errorLbl.Text = "Неверный логин или пароль";
                    passBox.Clear();
                    passBox.Focus();
                    return;
                }

                AuthUser = user;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка входа", ex);
                errorLbl.Text = "Ошибка при авторизации";
            }
        }
    }
}
