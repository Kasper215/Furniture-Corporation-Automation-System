using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Logging;

namespace trpolab.Forms
{
    // ===== ФОРМЫ ОТЧЁТОВ =====
    public class ReportsForm : Form
    {
        private DataGridView grid;
        private ComboBox reportType;
        private Button buildBtn;

        public ReportsForm()
        {
            this.Text = "Аналитические отчеты";
            this.Width = 900;
            this.Height = 550;
            this.StartPosition = FormStartPosition.CenterParent;

            Panel toolPanel = new Panel { Dock = DockStyle.Top, Height = 60 };

            Label lbl = new Label { Text = "Тип отчета:", Left = 10, Top = 20, Width = 80 };
            reportType = new ComboBox { Left = 100, Top = 17, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            reportType.Items.AddRange(new object[] {
                "Продажи по статусам",
                "Эффективность менеджеров",
                "Топ клиентов по сумме заказов",
                "Остатки материалов (Критические)"
            });
            reportType.SelectedIndex = 0;

            buildBtn = new Button { Text = "Сформировать", Left = 420, Top = 15, Width = 120 };
            buildBtn.Click += (s, e) => BuildReport();

            toolPanel.Controls.AddRange(new Control[] { lbl, reportType, buildBtn });

            grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = true, BackgroundColor = System.Drawing.Color.White };

            this.Controls.Add(grid);
            this.Controls.Add(toolPanel);

            BuildReport();
        }

        private void BuildReport()
        {
            try
            {
                grid.DataSource = null;
                switch (reportType.SelectedIndex)
                {
                    case 0: // Статусы
                        grid.DataSource = DataRepository.Orders.GroupBy(o => o.Status)
                            .Select(g => new { Статус = g.Key, Заказов = g.Count(), ОбщаяСумма = g.Sum(x => x.Amount) })
                            .OrderByDescending(x => x.ОбщаяСумма).ToList();
                        break;
                    case 1: // Менеджеры
                        grid.DataSource = DataRepository.Orders.GroupBy(o => o.Manager?.FullName ?? "Без менеджера")
                            .Select(g => new { Менеджер = g.Key, Заказов = g.Count(), ОбщаяСумма = g.Sum(x => x.Amount) })
                            .OrderByDescending(x => x.ОбщаяСумма).ToList();
                        break;
                    case 2: // Топ клиентов
                        grid.DataSource = DataRepository.Clients.Select(c => new {
                            Клиент = c.FullName,
                            Заказов = c.Orders.Count,
                            Сумма = c.GetTotalOrdersAmount()
                        }).OrderByDescending(x => x.Сумма).Take(10).ToList();
                        break;
                    case 3: // Остатки
                        grid.DataSource = DataRepository.Materials.Where(m => m.IsLowStock())
                            .Select(m => new { m.Article, m.Quantity, m.Price, Стоимость = m.Quantity * m.Price })
                            .ToList();
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Ошибка формирования отчета", ex);
            }
        }
    }
}
