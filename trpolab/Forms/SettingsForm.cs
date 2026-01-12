using System;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Logging;

namespace trpolab.Forms
{
    // ===== ФОРМЫ НАСТРОЕК =====
    public class SettingsForm : Form
    {
        public SettingsForm()
        {
            this.Text = "Настройки системы";
            this.Width = 400;
            this.Height = 300;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;

            FlowLayoutPanel panel = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20) };

            Button usersBtn = new Button { Text = "Управление пользователями", Width = 340, Height = 40 };
            usersBtn.Click += (s, e) => new UsersForm().ShowDialog();

            Button backupBtn = new Button { Text = "Создать резервную копию сейчас", Width = 340, Height = 40 };
            backupBtn.Click += async (s, e) => {
                try
                {
                    await DataRepository.SaveAllAsync();
                    MessageBox.Show("Бэкап успешно создан!");
                }
                catch (Exception ex)
                {
                    Logger.Error("Ошибка ручного бэкапа", ex);
                    MessageBox.Show("Ошибка бэкапа");
                }
            };

            Label info = new Label { Text = "Версия 2.0 (Security Update)\nВключено хеширование паролей\nВключено логирование событий", Width = 340, Height = 100, TextAlign = System.Drawing.ContentAlignment.MiddleCenter };

            panel.Controls.AddRange(new Control[] { usersBtn, backupBtn, info });
            this.Controls.Add(panel);
        }
    }
}
