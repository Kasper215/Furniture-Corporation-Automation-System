using System.Windows.Forms;
using System.IO;
using trpolab.Entities;
using trpolab.Forms;

namespace trpolab.Forms
{
    public partial class Form1 : Form
    {
        public static User? CurrentUser { get; set; }
        public Form1()
        {
            InitializeComponent();
            this.KeyPreview = true;
            if (CurrentUser != null)
                this.Text = $"Главная ({CurrentUser.FullName}, {CurrentUser.Role})";
            клиентыToolStripMenuItem.Click += (s, e) => new ClientsForm().ShowDialog();
            заказыToolStripMenuItem.Click += (s, e) => new OrdersForm().ShowDialog();
            складToolStripMenuItem.Click += (s, e) => new InventoryForm().ShowDialog();
            производствоToolStripMenuItem.Click += (s, e) => new ProductionForm().ShowDialog();
            отчетыToolStripMenuItem.Click += (s, e) => new ReportsForm().ShowDialog();
            настройкиToolStripMenuItem.Click += (s, e) => new SettingsForm().ShowDialog();

            // Логотип: пробуем рядом с exe (logo.png), затем в assets/logo.png
            var baseDir = AppContext.BaseDirectory;
            var directLogo = Path.Combine(baseDir, "logo.png");
            var assetsLogo = Path.Combine(baseDir, "assets", "logo.png");
            var path = File.Exists(directLogo) ? directLogo : (File.Exists(assetsLogo) ? assetsLogo : null);
            try
            {
                if (path != null)
                {
                    using var bmpTemp = new System.Drawing.Bitmap(path);
                    this.pictureBoxLogo.Image = new System.Drawing.Bitmap(bmpTemp);
                }
            }
            catch { /* игнорируем ошибки чтения логотипа */ }

            // F1 Help Support
            this.HelpButton = true;
            this.HelpRequested += (s, hlpevent) =>
            {
                var helpFile = Path.Combine(AppContext.BaseDirectory, "help.chm");
                if (File.Exists(helpFile))
                {
                    Help.ShowHelp(this, helpFile);
                }
                else
                {
                    // Fallback to web help if CHM not found (dev mode)
                    var webHelp = Path.Combine(AppContext.BaseDirectory, "Help", "index.html");
                    if (File.Exists(webHelp))
                    {
                        try
                        {
                            var ps = new System.Diagnostics.ProcessStartInfo(webHelp) { UseShellExecute = true };
                            System.Diagnostics.Process.Start(ps);
                        }
                        catch { MessageBox.Show("Справка не найдена."); }
                    }
                    else
                    {
                        MessageBox.Show("Файл справки (help.chm) не найден.");
                    }
                }
                hlpevent.Handled = true;
            };

            // F2 Web Help Shortcut
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F2)
                {
                    var webHelp = Path.Combine(AppContext.BaseDirectory, "Help", "index.html");
                    if (File.Exists(webHelp))
                    {
                        try
                        {
                            var ps = new System.Diagnostics.ProcessStartInfo(webHelp) { UseShellExecute = true };
                            System.Diagnostics.Process.Start(ps);
                        }
                        catch { MessageBox.Show("Не удалось открыть справку."); }
                    }
                    else
                    {
                        MessageBox.Show("Web-справка не найдена.");
                    }
                }
            };
        }
    }
}
