using System;
using System.Windows.Forms;
using trpolab.Data;
using trpolab.Logging;
using trpolab.Forms;

namespace trpolab
{
    internal static class Program
    {
        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // Настройка глобальной обработки исключений
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            try
            {
                Logger.Info("Запуск приложения");
                ApplicationConfiguration.Initialize();
                
                // Загрузка данных
                DataRepository.LoadAll();
                
                // Форма входа
                var loginForm = new LoginForm();
                if (loginForm.ShowDialog() == DialogResult.OK)
                {
                    Form1.CurrentUser = loginForm.AuthUser;
                    Logger.Info($"Пользователь '{loginForm.AuthUser?.Login ?? "неизвестно"}' успешно вошел в систему");
                    
                    // Сохранение при выходе
                    Application.ApplicationExit += (s, e) =>
                    {
                        try
                        {
                            Logger.Info("Выход из приложения, сохранение данных");
                            DataRepository.SaveAll();
                            Logger.Info("Приложение успешно закрыто");
                        }
                        catch (Exception ex)
                        {
                            Logger.Error("Не удалось сохранить данные при выходе", ex);
                        }
                    };
                    
                    Application.Run(new Form1());
                }
                else
                {
                    Logger.Info("Вход отменен, выход из приложения");
                }
            }
            catch (Exception ex)
            {
                Logger.Critical("Фатальная ошибка при запуске приложения", ex);
                MessageBox.Show(
                    $"Критическая ошибка при запуске приложения:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            Logger.Error("Необработанное исключение потока", e.Exception);
            MessageBox.Show(
                $"Произошла ошибка:\n{e.Exception.Message}",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                Logger.Critical("Необработанное исключение домена", ex);
                MessageBox.Show(
                    $"Критическая ошибка:\n{ex.Message}",
                    "Критическая ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}
