using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Entities;
using trpolab.Exceptions;
using trpolab.Logging;
using trpolab.Security;

namespace trpolab.Forms
{
    public class UsersForm : Form
    {
        private DataGridView grid;
        private Button addBtn, editBtn, deleteBtn;

        public UsersForm()
        {
            this.Text = "Пользователи";
            this.Width = 700;
            this.Height = 450;
            this.StartPosition = FormStartPosition.CenterParent;

            grid = new DataGridView { Dock = DockStyle.Top, Height = 320, ReadOnly = true, AutoGenerateColumns = true, SelectionMode = DataGridViewSelectionMode.FullRowSelect };

            Panel btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            addBtn = new Button { Text = "Добавить", Left = 10, Top = 15, Width = 100 };
            editBtn = new Button { Text = "Изменить", Left = 120, Top = 15, Width = 100 };
            deleteBtn = new Button { Text = "Удалить", Left = 230, Top = 15, Width = 100 };

            addBtn.Click += AddBtn_Click;
            editBtn.Click += EditBtn_Click;
            deleteBtn.Click += DeleteBtn_Click;

            btnPanel.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn });
            this.Controls.AddRange(new Control[] { grid, btnPanel });

            LoadUsers();
        }

        private void LoadUsers()
        {
            grid.DataSource = null;
            grid.DataSource = DataRepository.Users.Select(u => new { u.Login, u.FullName, u.Role, Пароль = "********" }).ToList();
        }

        private User? GetSelectedUser()
        {
            if (grid.SelectedRows.Count != 1) return null;
            string login = (string)grid.SelectedRows[0].Cells["Login"].Value;
            return DataRepository.Users.FirstOrDefault(x => x.Login == login);
        }

        private void AddBtn_Click(object? sender, EventArgs e)
        {
            var dlg = new UserEditForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    if (DataRepository.Users.Any(u => u.Login == dlg.UserLogin))
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует!");
                        return;
                    }

                    var user = new User { Login = dlg.UserLogin, Password = dlg.UserPassword, FullName = dlg.UserFullName, Role = dlg.UserRole };
                    user.Validate();
                    // Пароль будет захеширован при сохранении в репозитории, если мы используем методы SaveAll
                    // В нашей реализации DataRepository.AuthenticateUser хеширует, но InitTestData тоже. 
                    // В DataRepository.Write мы сохраняем как есть. 
                    //ВАЖНО: Добавим явное хеширование здесь для новых пользователей.
                    user.Password = PasswordHasher.HashPassword(user.Password);

                    DataRepository.Users.Add(user);
                    DataRepository.SaveAll();
                    LoadUsers();
                    Logger.Info($"Система: Создан пользователь {user.Login}");
                }
                catch (ValidationException ex) { MessageBox.Show(ex.Message); }
            }
        }

        private void EditBtn_Click(object? sender, EventArgs e)
        {
            var user = GetSelectedUser();
            if (user == null) return;

            var dlg = new UserEditForm(user.Login, "", user.FullName, user.Role, true);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                user.FullName = dlg.UserFullName;
                user.Role = dlg.UserRole;
                if (!string.IsNullOrEmpty(dlg.UserPassword))
                {
                    user.Password = PasswordHasher.HashPassword(dlg.UserPassword);
                }
                DataRepository.SaveAll();
                LoadUsers();
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            var user = GetSelectedUser();
            if (user == null) return;
            if (user.Login == "admin") { MessageBox.Show("Нельзя удалить встроенного администратора!"); return; }

            if (MessageBox.Show($"Удалить '{user.Login}'?", "Удаление", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                DataRepository.Users.Remove(user);
                DataRepository.SaveAll();
                LoadUsers();
                Logger.Warning($"Система: Удален пользователь {user.Login}");
            }
        }
    }

    public class UserEditForm : Form
    {
        public string UserLogin => loginBox.Text;
        public string UserPassword => passBox.Text;
        public string UserFullName => nameBox.Text;
        public string UserRole => roleBox.Text;

        private TextBox loginBox, passBox, nameBox, roleBox;

        public UserEditForm(string login = "", string pass = "", string name = "", string role = "Менеджер", bool edit = false)
        {
            this.Text = edit ? "Редактирование пользователя" : "Новый пользователь";
            this.Width = 400;
            this.Height = 350;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;

            Label l1 = new Label { Text = "Логин:", Left = 20, Top = 20, Width = 80 };
            loginBox = new TextBox { Left = 110, Top = 17, Width = 250, Text = login, ReadOnly = edit };

            Label l2 = new Label { Text = edit ? "Новый пароль:" : "Пароль:", Left = 20, Top = 60, Width = 100 };
            passBox = new TextBox { Left = 130, Top = 57, Width = 230, PasswordChar = '*' };

            Label l3 = new Label { Text = "ФИО:", Left = 20, Top = 100, Width = 80 };
            nameBox = new TextBox { Left = 110, Top = 97, Width = 250, Text = name };

            Label l4 = new Label { Text = "Роль:", Left = 20, Top = 140, Width = 80 };
            roleBox = new TextBox { Left = 110, Top = 137, Width = 250, Text = role };

            Button okBtn = new Button { Text = "ОК", Left = 180, Top = 230, Width = 90, DialogResult = DialogResult.OK };
            Button cancelBtn = new Button { Text = "Отмена", Left = 280, Top = 230, Width = 80, DialogResult = DialogResult.Cancel };

            this.Controls.AddRange(new Control[] { l1, loginBox, l2, passBox, l3, nameBox, l4, roleBox, okBtn, cancelBtn });
            this.AcceptButton = okBtn;
        }
    }
}
