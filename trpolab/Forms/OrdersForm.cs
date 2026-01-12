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
    // ===== ФОРМЫ ЗАКАЗОВ =====
    public class OrdersForm : Form
    {
        private DataGridView grid;
        private TextBox searchBox;
        private ComboBox statusFilter;
        private Button addBtn, editBtn, deleteBtn, refreshBtn, detailsBtn, toProdBtn, shipBtn;

        public OrdersForm()
        {
            this.Text = "Управление заказами";
            this.Width = 1000;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterParent;

            Panel toolPanel = new Panel { Dock = DockStyle.Top, Height = 50 };
            Label searchLbl = new Label { Text = "Поиск (клиент/ID):", Left = 10, Top = 15, Width = 110 };
            searchBox = new TextBox { Left = 125, Top = 12, Width = 150 };
            searchBox.TextChanged += (s, e) => LoadOrders();

            Label filterLbl = new Label { Text = "Статус:", Left = 290, Top = 15, Width = 50 };
            statusFilter = new ComboBox { Left = 345, Top = 12, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            statusFilter.Items.AddRange(new object[] { "Все", "Создан", "В производстве", "Отгружено" });
            statusFilter.SelectedIndex = 0;
            statusFilter.SelectedIndexChanged += (s, e) => LoadOrders();

            toolPanel.Controls.AddRange(new Control[] { searchLbl, searchBox, filterLbl, statusFilter });

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = System.Drawing.Color.White
            };

            Panel btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            addBtn = new Button { Text = "Новый заказ", Left = 10, Top = 15, Width = 100 };
            editBtn = new Button { Text = "Изменить", Left = 120, Top = 15, Width = 100 };
            deleteBtn = new Button { Text = "Удалить", Left = 230, Top = 15, Width = 100 };
            detailsBtn = new Button { Text = "Карточка", Left = 340, Top = 15, Width = 100 };
            toProdBtn = new Button { Text = "В производство", Left = 460, Top = 15, Width = 120 };
            shipBtn = new Button { Text = "Отгрузить", Left = 590, Top = 15, Width = 100 };
            refreshBtn = new Button { Text = "Обновить", Left = 850, Top = 15, Width = 100, Anchor = AnchorStyles.Right | AnchorStyles.Top };

            addBtn.Click += AddBtn_Click;
            editBtn.Click += EditBtn_Click;
            deleteBtn.Click += DeleteBtn_Click;
            refreshBtn.Click += (s, e) => LoadOrders();
            detailsBtn.Click += DetailsBtn_Click;
            toProdBtn.Click += ToProdBtn_Click;
            shipBtn.Click += ShipBtn_Click;

            btnPanel.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn, refreshBtn, detailsBtn, toProdBtn, shipBtn });

            this.Controls.Add(grid);
            this.Controls.Add(toolPanel);
            this.Controls.Add(btnPanel);

            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                var query = DataRepository.Orders.AsEnumerable();
                string search = searchBox.Text.ToLower();
                string? status = statusFilter.SelectedItem?.ToString();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    query = query.Where(o => o.Id.ToString().Contains(search) || (o.Client?.FullName ?? "").ToLower().Contains(search));
                }

                if (status != "Все")
                {
                    query = query.Where(o => o.Status == status);
                }

                grid.DataSource = null;
                grid.DataSource = query.OrderByDescending(o => o.Id).Select(o => new
                {
                    o.Id,
                    Дата = o.History.FirstOrDefault()?.DateTime.ToShortDateString(),
                    Клиент = o.Client?.FullName,
                    Менеджер = o.Manager?.FullName,
                    o.Status,
                    Сумма = o.Amount,
                    Позиций = o.Items.Count
                }).ToList();
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка загрузки заказов", ex);
            }
        }

        private Order? GetSelectedOrder()
        {
            if (grid.SelectedRows.Count != 1) return null;
            int id = (int)grid.SelectedRows[0].Cells["Id"].Value;
            return DataRepository.Orders.FirstOrDefault(x => x.Id == id);
        }

        private void AddBtn_Click(object? sender, EventArgs e)
        {
            var dlg = new OrderEditForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    var ord = new Order
                    {
                        Id = DataRepository.GetNextId(DataRepository.Orders),
                        Client = dlg.SelectedClient!,
                        Manager = dlg.SelectedManager!,
                        Items = dlg.OrderItems.ToList(),
                        Status = "Создан",
                        History = new List<OrderHistory> { new OrderHistory { DateTime = DateTime.Now, Status = "Создан", Comment = "Создание заказа" } }
                    };
                    ord.RecalculateAmount();
                    ord.Validate();

                    DataRepository.Orders.Add(ord);
                    ord.Client?.Orders.Add(ord);
                    DataRepository.SaveAll();
                    LoadOrders();
                    Logger.Info($"Создан заказ #{ord.Id} для клиента {ord.Client?.FullName}");
                }
                catch (ValidationException ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void EditBtn_Click(object? sender, EventArgs e)
        {
            var ord = GetSelectedOrder();
            if (ord == null) { MessageBox.Show("Не выбран заказ!"); return; }
            if (!ord.CanBeEdited()) { MessageBox.Show("Изменять можно только заказы в статусе 'Создан'"); return; }

            var dlg = new OrderEditForm(ord.Client, ord.Manager, ord.Items);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    ord.Client = dlg.SelectedClient!;
                    ord.Manager = dlg.SelectedManager!;
                    ord.Items = dlg.OrderItems.ToList();
                    ord.RecalculateAmount();
                    ord.Validate();

                    DataRepository.SaveAll();
                    LoadOrders();
                    Logger.Info($"Обновлен заказ #{ord.Id}");
                }
                catch (ValidationException ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            var ord = GetSelectedOrder();
            if (ord == null) { MessageBox.Show("Не выбран заказ!"); return; }

            if (ord.Status != "Создан")
            {
                MessageBox.Show("Нельзя удалить заказ, который уже в работе или отгружен!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return;
            }

            if (MessageBox.Show($"Удалить заказ #{ord.Id}?", "Подтвердите", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                DataRepository.Orders.Remove(ord);
                ord.Client?.Orders.Remove(ord);
                DataRepository.SaveAll();
                LoadOrders();
                Logger.Info($"Удален заказ #{ord.Id}");
            }
        }

        private void DetailsBtn_Click(object? sender, EventArgs e)
        {
            var order = GetSelectedOrder();
            if (order == null) return;
            new OrderDetailsForm(order).ShowDialog();
        }

        private void ToProdBtn_Click(object? sender, EventArgs e)
        {
            var order = GetSelectedOrder();
            if (order == null) return;
            if (order.Status != "Создан") { MessageBox.Show("Заказ уже в производстве или отгружен!"); return; }

            order.Status = "В производстве";
            order.History.Add(new OrderHistory { DateTime = DateTime.Now, Status = order.Status, Comment = "Передан в производство" });
            DataRepository.SaveAll();
            LoadOrders();
            Logger.Info($"Заказ #{order.Id} передан в производство");
        }

        private void ShipBtn_Click(object? sender, EventArgs e)
        {
            var order = GetSelectedOrder();
            if (order == null) return;
            if (order.Status != "В производстве") { MessageBox.Show("Отгрузить можно только заказы из производства!"); return; }

            try
            {
                // Проверка остатков (бизнес-логика)
                foreach (var itm in order.Items)
                {
                    if (itm.Item is Material mat)
                    {
                        if (mat.Quantity < itm.Quantity)
                        {
                            MessageBox.Show($"Недостаточно материала: {mat.Article} (нужно {itm.Quantity}, есть {mat.Quantity})");
                            return;
                        }
                        mat.Quantity -= itm.Quantity;
                    }
                }

                order.Status = "Отгружено";
                order.History.Add(new OrderHistory { DateTime = DateTime.Now, Status = order.Status, Comment = "Заказ отгружен" });
                DataRepository.SaveAll();
                LoadOrders();
                Logger.Info($"Заказ #{order.Id} отгружен");
                MessageBox.Show("Заказ успешно отгружен!");
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка при отгрузке", ex);
                MessageBox.Show("Ошибка при отгрузке");
            }
        }
    }

    public class OrderEditForm : Form
    {
        public Client? SelectedClient => clientsBox.SelectedItem as Client;
        public Employee? SelectedManager => managersBox.SelectedItem as Employee;
        public List<OrderItem> OrderItems => items;

        private ListBox prodBox, matBox, orderBox;
        private TextBox prodQtyBox, matQtyBox;
        private Button addProdBtn, addMatBtn, delBtn, okBtn, cancelBtn;
        private List<OrderItem> items = new();
        private ComboBox clientsBox, managersBox;

        public OrderEditForm(Client? client = null, Employee? manager = null, List<OrderItem>? existingItems = null)
        {
            this.Text = "Редактирование заказа";
            this.Width = 750;
            this.Height = 550;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;

            Label label1 = new Label { Text = "Клиент:", Left = 10, Top = 20, Width = 100 };
            clientsBox = new ComboBox { Left = 120, Top = 17, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            clientsBox.DataSource = DataRepository.Clients.OrderBy(c => c.FullName).ToList();
            clientsBox.DisplayMember = "FullName";
            if (client != null) clientsBox.SelectedItem = client;

            Label label2 = new Label { Text = "Менеджер:", Left = 10, Top = 55, Width = 100 };
            managersBox = new ComboBox { Left = 120, Top = 52, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
            managersBox.DataSource = DataRepository.Employees.OrderBy(e => e.FullName).ToList();
            managersBox.DisplayMember = "FullName";
            if (manager != null) managersBox.SelectedItem = manager;

            GroupBox itemsGroup = new GroupBox { Text = "Добавление позиций", Left = 10, Top = 90, Width = 715, Height = 220 };

            Label label3 = new Label { Text = "Товары", Left = 10, Top = 25, Width = 100 };
            prodBox = new ListBox { Left = 10, Top = 45, Width = 200, Height = 130 };
            prodBox.DataSource = DataRepository.Products.OrderBy(p => p.Description).ToList();
            prodBox.DisplayMember = "Description";
            prodQtyBox = new TextBox { Left = 220, Top = 45, Width = 50, Text = "1" };
            addProdBtn = new Button { Text = "Добавить товар", Left = 220, Top = 75, Width = 130 };
            addProdBtn.Click += AddProdBtn_Click;

            Label label4 = new Label { Text = "Материалы", Left = 370, Top = 25, Width = 100 };
            matBox = new ListBox { Left = 370, Top = 45, Width = 200, Height = 130 };
            matBox.DataSource = DataRepository.Materials.OrderBy(m => m.Article).ToList();
            matBox.DisplayMember = "Article";
            matQtyBox = new TextBox { Left = 580, Top = 45, Width = 50, Text = "1" };
            addMatBtn = new Button { Text = "Добавить материал", Left = 580, Top = 75, Width = 130 };
            addMatBtn.Click += AddMatBtn_Click;

            itemsGroup.Controls.AddRange(new Control[] { label3, prodBox, prodQtyBox, addProdBtn, label4, matBox, matQtyBox, addMatBtn });

            orderBox = new ListBox { Left = 10, Top = 320, Width = 715, Height = 120 };
            delBtn = new Button { Text = "Удалить выбранную позицию", Left = 10, Top = 450, Width = 200 };
            delBtn.Click += (s, e) => { if (orderBox.SelectedIndex != -1) { items.RemoveAt(orderBox.SelectedIndex); FillOrderBox(); } };

            okBtn = new Button { Text = "Сохранить", Left = 520, Top = 460, Width = 100, DialogResult = DialogResult.OK };
            cancelBtn = new Button { Text = "Отмена", Left = 630, Top = 460, Width = 80, DialogResult = DialogResult.Cancel };

            this.Controls.AddRange(new Control[] { label1, clientsBox, label2, managersBox, itemsGroup, orderBox, delBtn, okBtn, cancelBtn });

            if (existingItems != null)
            {
                items = existingItems.Select(x => new OrderItem { Id = x.Id, Item = x.Item, Quantity = x.Quantity, Price = x.Price }).ToList();
            }
            FillOrderBox();
        }

        private void AddProdBtn_Click(object? sender, EventArgs e)
        {
            if (prodBox.SelectedItem is Product p)
            {
                if (int.TryParse(prodQtyBox.Text, out int qty) && qty > 0)
                {
                    items.Add(new OrderItem { Id = items.Count + 1, Item = p, Quantity = qty, Price = p.Price });
                    FillOrderBox();
                }
                else MessageBox.Show("Введите корректное количество");
            }
        }

        private void AddMatBtn_Click(object? sender, EventArgs e)
        {
            if (matBox.SelectedItem is Material m)
            {
                if (int.TryParse(matQtyBox.Text, out int qty) && qty > 0)
                {
                    items.Add(new OrderItem { Id = items.Count + 1, Item = m, Quantity = qty, Price = m.Price });
                    FillOrderBox();
                }
                else MessageBox.Show("Введите корректное количество");
            }
        }

        private void FillOrderBox()
        {
            orderBox.DataSource = null;
            orderBox.DataSource = items.Select(i => i.ToString()).ToList();
        }
    }

    public class OrderDetailsForm : Form
    {
        public OrderDetailsForm(Order order)
        {
            this.Text = $"Детали заказа №{order.Id}";
            this.Width = 800;
            this.Height = 600;
            this.StartPosition = FormStartPosition.CenterParent;

            Label header = new Label
            {
                Text = $"Заказ #{order.Id} - {order.Status}\nКлиент: {order.Client?.FullName}\nСумма: {order.Amount:C2}",
                Dock = DockStyle.Top,
                Height = 70,
                Font = new System.Drawing.Font(this.Font.FontFamily, 12, System.Drawing.FontStyle.Bold)
            };

            TabControl tabs = new TabControl { Dock = DockStyle.Fill };

            TabPage page1 = new TabPage("Состав заказа");
            DataGridView itemsGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true };
            itemsGrid.DataSource = order.Items.Select(i => new
            {
                Наименование = i.Item is Product p ? p.Description : (i.Item is Material m ? m.Article : "Неизвестно"),
                Тип = i.Item is Product ? "Товар" : "Материал",
                Кол_во = i.Quantity,
                Цена = i.Price,
                Всего = i.GetTotalPrice()
            }).ToList();
            page1.Controls.Add(itemsGrid);

            TabPage page2 = new TabPage("История изменений");
            DataGridView histGrid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true };
            histGrid.DataSource = order.History.Select(h => new
            {
                Дата = h.GetFormattedDateTime(),
                h.Status,
                h.Comment
            }).ToList();
            page2.Controls.Add(histGrid);

            tabs.TabPages.AddRange(new TabPage[] { page1, page2 });

            this.Controls.Add(tabs);
            this.Controls.Add(header);
        }
    }
}
