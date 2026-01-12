using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Entities;
using trpolab.Logging;

namespace trpolab.Forms
{
    // ===== ФОРМЫ ПРОИЗВОДСТВА =====
    public class ProductionForm : Form
    {
        private DataGridView grid;
        private Button addBtn, editBtn, deleteBtn, refreshBtn;
        private static List<ProductionTask> Tasks = new();

        public ProductionForm()
        {
            this.Text = "Производственный контроль";
            this.Width = 850;
            this.Height = 500;
            this.StartPosition = FormStartPosition.CenterParent;

            grid = new DataGridView
            {
                Dock = DockStyle.Top,
                Height = 350,
                ReadOnly = true,
                AutoGenerateColumns = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = System.Drawing.Color.White
            };

            Panel btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 60 };
            addBtn = new Button { Text = "Новая задача", Left = 10, Top = 15, Width = 110 };
            editBtn = new Button { Text = "Изменить", Left = 130, Top = 15, Width = 110 };
            deleteBtn = new Button { Text = "Удалить", Left = 250, Top = 15, Width = 110 };
            refreshBtn = new Button { Text = "Обновить", Left = 370, Top = 15, Width = 110 };

            addBtn.Click += AddBtn_Click;
            editBtn.Click += EditBtn_Click;
            deleteBtn.Click += DeleteBtn_Click;
            refreshBtn.Click += (s, e) => LoadTasks();

            btnPanel.Controls.AddRange(new Control[] { addBtn, editBtn, deleteBtn, refreshBtn });

            this.Controls.Add(grid);
            this.Controls.Add(btnPanel);

            // Авто-генерация задач для заказов в производстве, если список пуст
            if (!Tasks.Any())
            {
                foreach (var o in DataRepository.Orders.Where(x => x.Status == "В производстве"))
                {
                    Tasks.Add(new ProductionTask { Id = Tasks.Count + 1, Order = o, Workshop = "Основной цех", Stage = "Подготовка", Status = "В работе" });
                }
                Logger.Info($"Сгенерировано {Tasks.Count} производственных задач из активных заказов");
            }

            LoadTasks();
        }

        private void LoadTasks()
        {
            grid.DataSource = null;
            grid.DataSource = Tasks.Select(t => new
            {
                t.Id,
                Заказ_ID = t.Order?.Id,
                Клиент = t.Order?.Client?.FullName,
                t.Workshop,
                t.Stage,
                t.Status
            }).ToList();
        }

        private ProductionTask? GetSelected()
        {
            if (grid.SelectedRows.Count != 1) return null;
            int id = (int)grid.SelectedRows[0].Cells["Id"].Value;
            return Tasks.FirstOrDefault(x => x.Id == id);
        }

        private void AddBtn_Click(object? sender, EventArgs e)
        {
            var dlg = new ProductionTaskEditForm();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                Tasks.Add(new ProductionTask
                {
                    Id = Tasks.Any() ? Tasks.Max(x => x.Id) + 1 : 1,
                    Order = dlg.SelectedOrder!,
                    Workshop = dlg.Workshop,
                    Stage = dlg.Stage,
                    Status = dlg.Status
                });
                LoadTasks();
                Logger.Info("Добавлена новая производственная задача");
            }
        }

        private void EditBtn_Click(object? sender, EventArgs e)
        {
            var p = GetSelected();
            if (p == null) return;
            var dlg = new ProductionTaskEditForm(p.Order, p.Workshop, p.Stage, p.Status);
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                p.Order = dlg.SelectedOrder!;
                p.Workshop = dlg.Workshop;
                p.Stage = dlg.Stage;
                p.Status = dlg.Status;
                LoadTasks();
                Logger.Info($"Обновлена производственная задача ID {p.Id}");
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            var p = GetSelected();
            if (p == null) return;
            if (MessageBox.Show("Удалить задачу?", "Удаление", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                Tasks.Remove(p);
                LoadTasks();
                Logger.Warning($"Удалена производственная задача ID {p.Id}");
            }
        }
    }

    public class ProductionTaskEditForm : Form
    {
        public Order? SelectedOrder => orderBox.SelectedItem as Order;
        public string Workshop => workBox.Text;
        public string Stage => stageBox.Text;
        public string Status => statusBox.Text;

        private ComboBox orderBox;
        private TextBox workBox, stageBox, statusBox;

        public ProductionTaskEditForm(Order? order = null, string workshop = "", string stage = "", string status = "")
        {
            this.Text = "Производственная задача";
            this.Width = 450;
            this.Height = 300;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;

            Label l1 = new Label { Text = "Заказ:", Left = 20, Top = 20, Width = 80 };
            orderBox = new ComboBox { Left = 110, Top = 17, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            orderBox.DataSource = DataRepository.Orders.Where(o => o.Status == "В производстве").ToList();
            orderBox.DisplayMember = "Id";
            if (order != null) orderBox.SelectedItem = order;

            Label l2 = new Label { Text = "Цех:", Left = 20, Top = 60, Width = 80 };
            workBox = new TextBox { Left = 110, Top = 57, Width = 300, Text = workshop };

            Label l3 = new Label { Text = "Этап:", Left = 20, Top = 100, Width = 80 };
            stageBox = new TextBox { Left = 110, Top = 97, Width = 300, Text = stage };

            Label l4 = new Label { Text = "Статус:", Left = 20, Top = 140, Width = 80 };
            statusBox = new TextBox { Left = 110, Top = 137, Width = 300, Text = status };

            Button okBtn = new Button { Text = "ОК", Left = 220, Top = 200, Width = 90, DialogResult = DialogResult.OK };
            Button cancelBtn = new Button { Text = "Отмена", Left = 320, Top = 200, Width = 90, DialogResult = DialogResult.Cancel };

            this.Controls.AddRange(new Control[] { l1, orderBox, l2, workBox, l3, stageBox, l4, statusBox, okBtn, cancelBtn });
        }
    }
}
