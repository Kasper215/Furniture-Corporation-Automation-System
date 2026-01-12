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
    // ===== ФОРМЫ СКЛАДА =====
    public class InventoryForm : Form
    {
        private DataGridView grid;
        private TextBox searchBox;
        private Button addBtn, editBtn, deleteBtn, refreshBtn;
        private ComboBox typeBox;

        private bool IsProductsMode => typeBox.SelectedIndex == 0;

        public InventoryForm()
        {
            this.Text = "Складской учет";
            this.Width = 800;
            this.Height = 500;
            this.StartPosition = FormStartPosition.CenterParent;

            Panel toolPanel = new Panel { Dock = DockStyle.Top, Height = 50 };

            typeBox = new ComboBox { Left = 10, Top = 12, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            typeBox.Items.AddRange(new object[] { "Товары", "Материалы" });
            typeBox.SelectedIndex = 0;
            typeBox.SelectedIndexChanged += (s, e) => LoadItems();

            Label searchLbl = new Label { Text = "Поиск:", Left = 180, Top = 15, Width = 50 };
            searchBox = new TextBox { Left = 235, Top = 12, Width = 200 };
            searchBox.TextChanged += (s, e) => LoadItems();

            toolPanel.Controls.AddRange(new Control[] { typeBox, searchLbl, searchBox });

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = System.Drawing.Color.White
            };

            Panel btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            addBtn = new Button { Text = "Добавить", Left = 10, Top = 15, Width = 100 };
            editBtn = new Button { Text = "Изменить", Left = 120, Top = 15, Width = 100 };
            deleteBtn = new Button { Text = "Удалить", Left = 230, Top = 15, Width = 100 };
            refreshBtn = new Button { Text = "Обновить", Left = 340, Top = 15, Width = 100 };

            addBtn.Click += AddBtn_Click;
            editBtn.Click += EditBtn_Click;
            deleteBtn.Click += DeleteBtn_Click;
            refreshBtn.Click += (s, e) => LoadItems();

            btnPanel.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn, refreshBtn });

            this.Controls.Add(grid);
            this.Controls.Add(toolPanel);
            this.Controls.Add(btnPanel);

            LoadItems();
        }

        private void LoadItems()
        {
            try
            {
                string filter = searchBox.Text.ToLower();
                grid.DataSource = null;

                if (IsProductsMode)
                {
                    var query = DataRepository.Products.AsEnumerable();
                    if (!string.IsNullOrWhiteSpace(filter))
                        query = query.Where(p => p.Description.ToLower().Contains(filter) || p.Article.ToLower().Contains(filter));

                    grid.DataSource = query.Select(p => new { p.Id, p.Article, p.Description, p.Price }).ToList();
                }
                else
                {
                    var query = DataRepository.Materials.AsEnumerable();
                    if (!string.IsNullOrWhiteSpace(filter))
                        query = query.Where(m => m.Article.ToLower().Contains(filter));

                    grid.DataSource = query.Select(m => new { m.Id, m.Article, m.Quantity, m.Price, Состояние = m.IsLowStock() ? "Мало!" : "ОК" }).ToList();
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка загрузки склада", ex);
            }
        }

        private object? GetSelectedItem()
        {
            if (grid.SelectedRows.Count != 1) return null;
            return grid.SelectedRows[0].DataBoundItem;
        }

        private void AddBtn_Click(object? sender, EventArgs e)
        {
            try
            {
                if (IsProductsMode)
                {
                    var dlg = new ProductEditForm();
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        var prod = new Product { Id = DataRepository.GetNextId(DataRepository.Products), Article = dlg.Article, Description = dlg.Description, Price = dlg.Price };
                        prod.Validate();
                        DataRepository.Products.Add(prod);
                    }
                }
                else
                {
                    var dlg = new MaterialEditForm();
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        var mat = new Material { Id = DataRepository.GetNextId(DataRepository.Materials), Article = dlg.Article, Quantity = dlg.Quantity, Price = dlg.Price };
                        mat.Validate();
                        DataRepository.Materials.Add(mat);
                    }
                }
                DataRepository.SaveAll();
                LoadItems();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void EditBtn_Click(object? sender, EventArgs e)
        {
            var obj = GetSelectedItem();
            if (obj == null) return;

            dynamic selected = obj;
            int id = selected.Id;

            try
            {
                if (IsProductsMode)
                {
                    var prod = DataRepository.Products.First(x => x.Id == id);
                    var dlg = new ProductEditForm(prod.Article, prod.Description, prod.Price);
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        prod.Article = dlg.Article;
                        prod.Description = dlg.Description;
                        prod.Price = dlg.Price;
                        prod.Validate();
                    }
                }
                else
                {
                    var mat = DataRepository.Materials.First(x => x.Id == id);
                    var dlg = new MaterialEditForm(mat.Article, mat.Quantity, mat.Price);
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        mat.Article = dlg.Article;
                        mat.Quantity = dlg.Quantity;
                        mat.Price = dlg.Price;
                        mat.Validate();
                    }
                }
                DataRepository.SaveAll();
                LoadItems();
            }
            catch (ValidationException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            var obj = GetSelectedItem();
            if (obj == null) return;
            dynamic selected = obj;
            int id = selected.Id;

            if (MessageBox.Show("Вы уверены?", "Удаление", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                if (IsProductsMode) DataRepository.Products.RemoveAll(x => x.Id == id);
                else DataRepository.Materials.RemoveAll(x => x.Id == id);

                DataRepository.SaveAll();
                LoadItems();
            }
        }
    }

    // Базовый класс для форм редактирования (Pull Up Field, Pull Up Method)
    public abstract class BaseEditForm : Form
    {
        protected TextBox artBox = null!, priceBox = null!;  // Pull Up Field: общие поля вынесены в базовый класс

        public string Article => artBox.Text;
        public decimal Price => decimal.TryParse(priceBox.Text, out var v) ? v : 0;

        // Pull Up Method: общий метод добавления кнопок OK/Отмена
        protected void AddOkCancelButtons(int topPosition)
        {
            Button okBtn = new Button { Text = "OK", Left = 60, Top = topPosition, Width = 80 };
            Button cancelBtn = new Button { Text = "Отмена", Left = 180, Top = topPosition, Width = 80 };
            okBtn.Click += (s, e) => { this.DialogResult = DialogResult.OK; this.Close(); };
            cancelBtn.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(okBtn);
            this.Controls.Add(cancelBtn);
        }

        // Pull Up Method: общий метод добавления поля "Артикул"
        protected void AddArticleField(string article)
        {
            Label l1 = new Label { Text = "Артикул", Left = 10, Top = 20, Width = 80 };
            artBox = new TextBox { Left = 100, Top = 20, Width = 200, Text = article };
            this.Controls.Add(l1);
            this.Controls.Add(artBox);
        }

        // Pull Up Method: общий метод добавления поля "Цена"
        protected void AddPriceField(int topPosition, decimal price)
        {
            Label l3 = new Label { Text = "Цена", Left = 10, Top = topPosition, Width = 80 };
            priceBox = new TextBox { Left = 100, Top = topPosition, Width = 200, Text = price.ToString() };
            this.Controls.Add(l3);
            this.Controls.Add(priceBox);
        }
    }

    public class ProductEditForm : BaseEditForm
    {
        public string Description => descBox.Text;
        TextBox descBox = null!;  // Push Down Field: специфичное поле осталось в подклассе
        public ProductEditForm(string article = "", string description = "", decimal price = 0)
        {
            this.Text = "Товар";
            this.Width = 350;
            this.Height = 220;
            AddArticleField(article);  // Использование метода из базового класса
            Label l2 = new Label { Text = "Описание", Left = 10, Top = 60, Width = 80 };
            descBox = new TextBox { Left = 100, Top = 60, Width = 200, Text = description };
            this.Controls.Add(l2);
            this.Controls.Add(descBox);
            AddPriceField(100, price);  // Использование метода из базового класса
            AddOkCancelButtons(150);  // Использование метода из базового класса
        }
    }

    public class MaterialEditForm : BaseEditForm
    {
        public int Quantity => int.TryParse(quantityBox.Text, out var v) ? v : 0;
        TextBox quantityBox = null!;  // Push Down Field: специфичное поле осталось в подклассе
        public MaterialEditForm(string article = "", int quantity = 0, decimal price = 0)
        {
            this.Text = "Материал";
            this.Width = 350;
            this.Height = 250;
            AddArticleField(article);  // Использование метода из базового класса
            Label l2 = new Label { Text = "Остаток", Left = 10, Top = 60, Width = 80 };
            quantityBox = new TextBox { Left = 100, Top = 60, Width = 200, Text = quantity.ToString() };
            this.Controls.Add(l2);
            this.Controls.Add(quantityBox);
            AddPriceField(100, price);  // Использование метода из базового класса
            AddOkCancelButtons(180);  // Использование метода из базового класса
        }
    }
}
