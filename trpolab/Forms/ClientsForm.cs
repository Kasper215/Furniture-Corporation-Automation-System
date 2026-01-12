using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Entities;
using trpolab.Exceptions;
using trpolab.Logging;

namespace trpolab.Forms
{
    // ===== ФОРМЫ КЛИЕНТОВ =====
    public class ClientsForm : Form
    {
        private DataGridView grid;
        private TextBox searchBox;
        private Button addBtn, editBtn, deleteBtn, refreshBtn;

        public ClientsForm()
        {
            this.Text = "Управление клиентами";
            this.Width = 800;
            this.Height = 500;
            this.StartPosition = FormStartPosition.CenterParent;

            Panel toolPanel = new Panel { Dock = DockStyle.Top, Height = 50 };
            Label searchLbl = new Label { Text = "Поиск:", Left = 10, Top = 15, Width = 50 };
            searchBox = new TextBox { Left = 65, Top = 12, Width = 200 };
            searchBox.TextChanged += (s, e) => LoadClients();

            toolPanel.Controls.Add(searchLbl);
            toolPanel.Controls.Add(searchBox);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = System.Drawing.Color.White,
                BorderStyle = BorderStyle.None
            };

            Panel btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            addBtn = new Button { Text = "Добавить", Left = 10, Top = 15, Width = 100 };
            editBtn = new Button { Text = "Изменить", Left = 120, Top = 15, Width = 100 };
            deleteBtn = new Button { Text = "Удалить", Left = 230, Top = 15, Width = 100 };
            refreshBtn = new Button { Text = "Обновить", Left = 340, Top = 15, Width = 100 };

            addBtn.Click += AddBtn_Click;
            editBtn.Click += EditBtn_Click;
            deleteBtn.Click += DeleteBtn_Click;
            refreshBtn.Click += (s, e) => LoadClients();

            btnPanel.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn, refreshBtn });

            this.Controls.Add(grid);
            this.Controls.Add(toolPanel);
            this.Controls.Add(btnPanel);

            LoadClients();
        }

        private void LoadClients()
        {
            try
            {
                var query = DataRepository.Clients.AsEnumerable();
                string filter = searchBox.Text.ToLower();

                if (!string.IsNullOrWhiteSpace(filter))
                {
                    query = query.Where(c => c.FullName.ToLower().Contains(filter) || c.Contacts.ToLower().Contains(filter));
                }

                grid.DataSource = null;
                grid.DataSource = query.OrderBy(c => c.FullName).Select(c => new
                {
                    c.Id,
                    ФИО = c.FullName,
                    Контакты = c.Contacts,
                    Заказов = c.Orders.Count,
                    Сумма = c.GetTotalOrdersAmount()
                }).ToList();
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка загрузки клиентов", ex);
            }
        }

        private Client? GetSelectedClient()
        {
            if (grid.SelectedRows.Count != 1) return null;
            int id = (int)grid.SelectedRows[0].Cells["Id"].Value;
            return DataRepository.Clients.FirstOrDefault(x => x.Id == id);
        }

        private void AddBtn_Click(object? sender, EventArgs e)
        {
            var dlg = new ClientEditForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var client = new Client
                    {
                        Id = DataRepository.GetNextId(DataRepository.Clients),
                        FullName = dlg.FullName,
                        Contacts = dlg.Contacts
                    };
                    client.Validate();
                    DataRepository.Clients.Add(client);
                    DataRepository.SaveAll();
                    LoadClients();
                    Logger.Info($"Добавлен новый клиент: {client.FullName}");
                }
                catch (ValidationException ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    Logger.Error("Не удалось добавить клиента", ex);
                    MessageBox.Show("Ошибка при сохранении клиента");
                }
            }
        }

        private void EditBtn_Click(object? sender, EventArgs e)
        {
            var client = GetSelectedClient();
            if (client == null) { MessageBox.Show("Выберите клиента!"); return; }

            var dlg = new ClientEditForm(client.FullName) { Contacts = client.Contacts };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    client.FullName = dlg.FullName;
                    client.Contacts = dlg.Contacts;
                    client.Validate();
                    DataRepository.SaveAll();
                    LoadClients();
                    Logger.Info($"Обновлен клиент ID {client.Id}");
                }
                catch (ValidationException ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка валидации", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            var client = GetSelectedClient();
            if (client == null) { MessageBox.Show("Выберите клиента!"); return; }

            if (client.Orders.Any())
            {
                MessageBox.Show("Нельзя удалить клиента, у которого есть заказы!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            if (MessageBox.Show($"Удалить клиента {client.FullName}?", "Подтвердите", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                DataRepository.Clients.Remove(client);
                DataRepository.SaveAll();
                LoadClients();
                Logger.Info($"Удален клиент ID {client.Id}");
            }
        }
    }

    public class ClientEditForm : Form
    {
        public string FullName { get => nameBox.Text; set => nameBox.Text = value; }
        public string Contacts { get => contactsBox.Text; set => contactsBox.Text = value; }
        private TextBox nameBox, contactsBox;

        public ClientEditForm(string name = "")
        {
            this.Text = string.IsNullOrEmpty(name) ? "Добавление клиента" : "Редактирование клиента";
            this.Width = 400;
            this.Height = 250;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;

            Label nameLbl = new Label { Text = "ФИО:", Left = 20, Top = 20, Width = 100 };
            nameBox = new TextBox { Left = 130, Top = 17, Width = 230, Text = name };

            Label contLbl = new Label { Text = "Контакты:", Left = 20, Top = 60, Width = 100 };
            contactsBox = new TextBox { Left = 130, Top = 57, Width = 230, Multiline = true, Height = 60 };

            Button okBtn = new Button { Text = "ОК", Left = 180, Top = 140, Width = 100, DialogResult = DialogResult.OK };
            Button cancelBtn = new Button { Text = "Отмена", Left = 290, Top = 140, Width = 80, DialogResult = DialogResult.Cancel };

            this.AcceptButton = okBtn;
            this.CancelButton = cancelBtn;

            this.Controls.Add(nameLbl); this.Controls.Add(nameBox);
            this.Controls.Add(contLbl); this.Controls.Add(contactsBox);
            this.Controls.Add(okBtn); this.Controls.Add(cancelBtn);
        }
    }
}
