using System;
using System.IO;
using System.Text;

namespace trpolab.Logging
{
    /// <summary>
    /// Простой файловый логгер для событий приложения и ошибок
    /// </summary>
    public static class Logger
    {
        private static readonly string LogDirectory = Path.Combine(AppContext.BaseDirectory, "logs");
        private static readonly object LockObject = new object();

        public enum LogLevel
        {
            Debug,
            Info,
            Warning,
            Error,
            Critical
        }

        static Logger()
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
            }
            catch
            {
                // Если не удалось создать директорию логов, логирование будет молча игнорироваться
            }
        }

        /// <summary>
        /// Логирует сообщение с указанным уровнем
        /// </summary>
        public static void Log(LogLevel level, string message, Exception? exception = null)
        {
            try
            {
                var logEntry = FormatLogEntry(level, message, exception);
                WriteToFile(logEntry);

                // Также выводим в консоль в режиме отладки
                #if DEBUG
                Console.WriteLine(logEntry);
                #endif
            }
            catch
            {
                // Логирование никогда не должно выбрасывать исключения
            }
        }

        public static void Debug(string message) => Log(LogLevel.Debug, message);
        public static void Info(string message) => Log(LogLevel.Info, message);
        public static void Warning(string message) => Log(LogLevel.Warning, message);
        public static void Error(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);
        public static void Critical(string message, Exception? exception = null) => Log(LogLevel.Critical, message, exception);

        private static string FormatLogEntry(LogLevel level, string message, Exception? exception)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}");

            if (exception != null)
            {
                sb.AppendLine($"Исключение: {exception.GetType().Name}");
                sb.AppendLine($"Сообщение: {exception.Message}");
                sb.AppendLine($"Трассировка стека: {exception.StackTrace}");

                if (exception.InnerException != null)
                {
                    sb.AppendLine($"Внутреннее исключение: {exception.InnerException.Message}");
                }
            }

            return sb.ToString();
        }

        private static void WriteToFile(string logEntry)
        {
            lock (LockObject)
            {
                try
                {
                    var logFileName = $"app_{DateTime.Now:yyyy-MM-dd}.log";
                    var logFilePath = Path.Combine(LogDirectory, logFileName);

                    File.AppendAllText(logFilePath, logEntry + Environment.NewLine);

                    // Очистка старых логов (оставляем за последние 30 дней)
                    CleanupOldLogs();
                }
                catch
                {
                    // Игнорируем ошибки при записи
                }
            }
        }

        private static void CleanupOldLogs()
        {
            try
            {
                var files = Directory.GetFiles(LogDirectory, "app_*.log");
                var cutoffDate = DateTime.Now.AddDays(-30);

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        fileInfo.Delete();
                    }
                }
            }
            catch
            {
                // Игнорируем ошибки при очистке
            }
        }
    }
}
