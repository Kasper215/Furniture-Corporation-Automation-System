using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using trpolab.Entities;
using trpolab.Exceptions;
using trpolab.Logging;
using trpolab.Security;

namespace trpolab.Data
{
    /// <summary>
    /// Репозиторий для управления данными приложения с поддержкой асинхронных операций и обработки ошибок
    /// </summary>
    public static class DataRepository
    {
        public static List<User> Users = new();
        public static List<Client> Clients = new();
        public static List<Product> Products = new();
        public static List<Material> Materials = new();
        public static List<Order> Orders = new();
        public static List<Employee> Employees = new();
        public static List<Supplier> Suppliers = new();

        private static readonly string DataDir = Path.Combine(AppContext.BaseDirectory, "data");
        private static readonly string BackupDir = Path.Combine(AppContext.BaseDirectory, "data", "backups");
        private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions 
        { 
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        /// <summary>
        /// Загружает все данные из JSON-файлов асинхронно
        /// </summary>
        public static async Task LoadAllAsync()
        {
            try
            {
                Logger.Info("Запуск операции загрузки данных");
                Directory.CreateDirectory(DataDir);

                if (!File.Exists(Path.Combine(DataDir, "users.json")))
                {
                    Logger.Info("Существующие данные не найдены, инициализация тестовых данных");
                    InitTestData();
                    await SaveAllAsync().ConfigureAwait(false);
                    return;
                }

                // Load all entities in parallel for better performance
                var usersTask = ReadAsync<List<User>>("users.json");
                var clientsTask = ReadAsync<List<Client>>("clients.json");
                var employeesTask = ReadAsync<List<Employee>>("employees.json");
                var productsTask = ReadAsync<List<Product>>("products.json");
                var materialsTask = ReadAsync<List<Material>>("materials.json");
                var suppliersTask = ReadAsync<List<Supplier>>("suppliers.json");
                var orderDtosTask = ReadAsync<List<OrderDto>>("orders.json");

                await Task.WhenAll(usersTask, clientsTask, employeesTask, productsTask, 
                                   materialsTask, suppliersTask, orderDtosTask).ConfigureAwait(false);

                Users = await usersTask.ConfigureAwait(false) ?? new();
                Clients = await clientsTask.ConfigureAwait(false) ?? new();
                Employees = await employeesTask.ConfigureAwait(false) ?? new();
                Products = await productsTask.ConfigureAwait(false) ?? new();
                Materials = await materialsTask.ConfigureAwait(false) ?? new();
                Suppliers = await suppliersTask.ConfigureAwait(false) ?? new();
                var orderDtos = await orderDtosTask.ConfigureAwait(false) ?? new();

                // Restore orders from DTOs
                Orders = new List<Order>();
                foreach (var dto in orderDtos)
                {
                    RestoreOrderFromDto(dto);
                }

                Logger.Info($"Данные успешно загружены: {Users.Count} пользователей, {Clients.Count} клиентов, {Orders.Count} заказов");
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось загрузить данные", ex);
                throw new DataLoadException("Не удалось загрузить данные приложения", ex);
            }
        }

        /// <summary>
        /// Synchronous wrapper for LoadAllAsync
        /// </summary>
        public static void LoadAll()
        {
            // Use Task.Run to avoid deadlocks on UI thread
            Task.Run(async () => await LoadAllAsync().ConfigureAwait(false)).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Сохраняет все данные в JSON-файлы асинхронно с созданием резервной копии
        /// </summary>
        public static async Task SaveAllAsync()
        {
            try
            {
                Logger.Info("Запуск операции сохранения данных");
                Directory.CreateDirectory(DataDir);

                // Create backup before saving
                await CreateBackupAsync().ConfigureAwait(false);

                // ... (items mapping logic omitted for brevity in instruction but kept in tool call)
                var orderDtos = Orders.Select(o => new OrderDto
                {
                    Id = o.Id,
                    ClientId = o.Client?.Id ?? 0,
                    ManagerId = o.Manager?.Id ?? 0,
                    Status = o.Status,
                    Amount = o.Amount,
                    History = o.History,
                    Items = o.Items?.Select(i => new OrderItemDto
                    {
                        Id = i.Id,
                        Kind = i.Item is Product ? "Product" : "Material",
                        RefId = i.Item is Product p ? p.Id : (i.Item is Material m ? m.Id : 0),
                        Quantity = i.Quantity,
                        Price = i.Price
                    }).ToList()
                }).ToList();

                // Save all entities in parallel
                var tasks = new List<Task>
                {
                    WriteAsync("users.json", Users),
                    WriteAsync("clients.json", Clients),
                    WriteAsync("employees.json", Employees),
                    WriteAsync("products.json", Products),
                    WriteAsync("materials.json", Materials),
                    WriteAsync("suppliers.json", Suppliers),
                    WriteAsync("orders.json", orderDtos)
                };

                await Task.WhenAll(tasks).ConfigureAwait(false);
                Logger.Info("Данные успешно сохранены");
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось сохранить данные", ex);
                throw new DataSaveException("Не удалось сохранить данные приложения", ex);
            }
        }

        /// <summary>
        /// Synchronous wrapper for SaveAllAsync
        /// </summary>
        public static void SaveAll()
        {
            // Use Task.Run to avoid deadlocks on UI thread
            Task.Run(async () => await SaveAllAsync().ConfigureAwait(false)).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Creates a backup of current data
        /// </summary>
        private static async Task CreateBackupAsync()
        {
            try
            {
                Directory.CreateDirectory(BackupDir);
                var backupSubDir = Path.Combine(BackupDir, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                Directory.CreateDirectory(backupSubDir);

                var files = Directory.GetFiles(DataDir, "*.json");
                foreach (var file in files)
                {
                    var fileName = Path.GetFileName(file);
                    var destFile = Path.Combine(backupSubDir, fileName);
                    await Task.Run(() => File.Copy(file, destFile, true)).ConfigureAwait(false);
                }

                // Очистка старых бэкапов (оставляем последние 10)
                CleanupOldBackups();
                Logger.Debug($"Бэкап создан в {backupSubDir}");
            }
            catch (Exception ex)
            {
                Logger.Warning($"Не удалось создать бэкап: {ex.Message}");
                // Don't throw - backup failure shouldn't prevent save
            }
        }

        /// <summary>
        /// Removes old backup directories, keeping only the most recent ones
        /// </summary>
        private static void CleanupOldBackups()
        {
            try
            {
                var backupDirs = Directory.GetDirectories(BackupDir)
                    .Select(d => new DirectoryInfo(d))
                    .OrderByDescending(d => d.CreationTime)
                    .Skip(10)
                    .ToList();

                foreach (var dir in backupDirs)
                {
                    dir.Delete(true);
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Не удалось очистить старые бэкапы: {ex.Message}");
            }
        }

        /// <summary>
        /// Восстанавливает заказ из формата DTO
        /// </summary>
        private static void RestoreOrderFromDto(OrderDto dto)
        {
            try
            {
                var ord = new Order
                {
                    Id = dto.Id,
                    Client = Clients.FirstOrDefault(c => c.Id == dto.ClientId) ?? null!,
                    Manager = Employees.FirstOrDefault(e => e.Id == dto.ManagerId) ?? null!,
                    Status = dto.Status,
                    Amount = dto.Amount,
                    History = dto.History ?? new()
                };

                ord.Items = new List<OrderItem>();
                foreach (var it in dto.Items ?? new())
                {
                    object? itemObj = it.Kind == "Product"
                        ? (object?)Products.FirstOrDefault(p => p.Id == it.RefId)
                        : (object?)Materials.FirstOrDefault(m => m.Id == it.RefId);
                    
                    if (itemObj != null)
                    {
                        ord.Items.Add(new OrderItem 
                        { 
                            Id = it.Id, 
                            Item = itemObj, 
                            Quantity = it.Quantity, 
                            Price = it.Price 
                        });
                    }
                }

                Orders.Add(ord);
                if (ord.Client != null) 
                    ord.Client.Orders.Add(ord);
            }
            catch (Exception ex)
            {
                Logger.Warning($"Не удалось восстановить заказ {dto.Id}: {ex.Message}");
            }
        }

        /// <summary>
        /// Читает и десериализует данные из JSON-файла асинхронно
        /// </summary>
        private static async Task<T?> ReadAsync<T>(string fileName)
        {
            var filePath = Path.Combine(DataDir, fileName);
            if (!File.Exists(filePath))
            {
                Logger.Debug($"Файл не найден: {fileName}");
                return default;
            }

            try
            {
                var json = await File.ReadAllTextAsync(filePath).ConfigureAwait(false);
                return JsonSerializer.Deserialize<T>(json, JsonOpts);
            }
            catch (Exception ex)
            {
                Logger.Error($"Не удалось прочитать {fileName}", ex);
                throw new DataLoadException($"Не удалось прочитать {fileName}", ex);
            }
        }

        /// <summary>
        /// Сериализует и записывает данные в JSON-файл асинхронно
        /// </summary>
        private static async Task WriteAsync<T>(string fileName, T obj)
        {
            var filePath = Path.Combine(DataDir, fileName);
            try
            {
                var json = JsonSerializer.Serialize(obj, JsonOpts);
                await File.WriteAllTextAsync(filePath, json).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Logger.Error($"Не удалось записать {fileName}", ex);
                throw new DataSaveException($"Не удалось записать {fileName}", ex);
            }
        }

        /// <summary>
        /// Инициализирует тестовые данные с хешированными паролями
        /// </summary>
        public static void InitTestData(int multiplier = 1)
        {
            try
            {
                Logger.Info("Инициализация тестовых данных");
                if (multiplier < 1) multiplier = 1;

                // Create users with hashed passwords
                Users.Add(new User 
                { 
                    Login = "admin", 
                    Password = PasswordHasher.HashPassword("admin"), 
                    FullName = "Администратор", 
                    Role = "Администратор" 
                });
                Users.Add(new User 
                { 
                    Login = "manager", 
                    Password = PasswordHasher.HashPassword("manager"), 
                    FullName = "Менеджер", 
                    Role = "Менеджер" 
                });

                // Create employees
                for (int i = 1; i <= 5; i++)
                    Employees.Add(new Employee 
                    { 
                        Id = i, 
                        FullName = $"Сотрудник {i}", 
                        Position = "Оператор", 
                        Contacts = $"phone{i}@mail.ru" 
                    });

                // Create clients
                for (int i = 1; i <= 10; i++)
                    Clients.Add(new Client 
                    { 
                        Id = i, 
                        FullName = $"Клиент {i}", 
                        Contacts = $"client{i}@local.ru" 
                    });

                // Create products
                for (int i = 1; i <= 20; i++)
                    Products.Add(new Product 
                    { 
                        Id = i, 
                        Article = $"P-{i:000}", 
                        Description = $"Товар {i}", 
                        Price = 1000 + i * 50, 
                        PhotoPath = "" 
                    });

                // Create materials
                for (int i = 1; i <= 10; i++)
                    Materials.Add(new Material 
                    { 
                        Id = i, 
                        Article = $"M-{i:000}", 
                        Quantity = 200 - i * 5, 
                        Price = 100 + i * 7 
                    });

                // Create suppliers
                for (int i = 1; i <= 3; i++)
                    Suppliers.Add(new Supplier 
                    { 
                        Id = i, 
                        Name = $"Поставщик {i}", 
                        Contacts = $"supplier{i}@firm.ru", 
                        Materials = Materials.Skip((i - 1) * 3).Take(3).ToList() 
                    });

                // Create orders
                for (int i = 1; i <= 5; i++)
                {
                    var client = Clients[i - 1];
                    var manager = Employees[0];
                    var order = new Order
                    {
                        Id = i,
                        Client = client,
                        Manager = manager,
                        Status = "Создан",
                        Amount = 2500 + i * 100,
                        Items = new List<OrderItem> 
                        {
                            new OrderItem 
                            { 
                                Id = i * 10 + 1, 
                                Item = Products[i], 
                                Quantity = 2, 
                                Price = Products[i].Price 
                            },
                            new OrderItem 
                            { 
                                Id = i * 10 + 2, 
                                Item = Materials[i], 
                                Quantity = 5, 
                                Price = Materials[i].Price 
                            }
                        },
                        History = new List<OrderHistory> 
                        {
                            new OrderHistory 
                            { 
                                DateTime = DateTime.Today.AddDays(-i), 
                                Status = "Создан", 
                                Comment = "Первичное создание заказа" 
                            }
                        }
                    };
                    Orders.Add(order);
                    client.Orders.Add(order);
                }

                Logger.Info("Тестовые данные успешно инициализированы");
            }
            catch (Exception ex)
            {
                Logger.Error("Не удалось инициализировать тестовые данные", ex);
                throw;
            }
        }

        /// <summary>
        /// Получает следующий доступный ID для коллекции
        /// </summary>
        public static int GetNextId<T>(List<T> collection) where T : class
        {
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty == null) return 1;

            var maxId = collection
                .Select(item => (int)(idProperty.GetValue(item) ?? 0))
                .DefaultIfEmpty(0)
                .Max();

            return maxId + 1;
        }

        /// <summary>
        /// Проверяет учетные данные пользователя
        /// </summary>
        public static User? AuthenticateUser(string login, string password)
        {
            try
            {
                var user = Users.FirstOrDefault(u => u.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
                if (user == null)
                {
                    Logger.Warning($"Попытка входа не удалась: пользователь '{login}' не найден");
                    return null;
                }

                // Check if password is hashed or plain text (for backward compatibility)
                bool isValid = PasswordHasher.IsPasswordHashed(user.Password)
                    ? PasswordHasher.VerifyPassword(password, user.Password)
                    : user.Password == password;

                if (isValid)
                {
                    Logger.Info($"Пользователь '{login}' успешно аутентифицирован");
                    
                    // Upgrade plain text password to hashed if needed
                    if (!PasswordHasher.IsPasswordHashed(user.Password))
                    {
                        user.Password = PasswordHasher.HashPassword(password);
                        SaveAll();
                        Logger.Info($"Пароль обновлен до хэшированного формата для пользователя '{login}'");
                    }
                    
                    return user;
                }

                Logger.Warning($"Попытка входа не удалась: неверный пароль для пользователя '{login}'");
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error($"Ошибка аутентификации для пользователя '{login}'", ex);
                throw new AuthenticationException("Ошибка аутентификации");
            }
        }

        #region DTO Classes

        private class OrderDto
        {
            public int Id { get; set; }
            public int ClientId { get; set; }
            public int ManagerId { get; set; }
            public string Status { get; set; } = string.Empty;
            public decimal Amount { get; set; }
            public List<OrderItemDto>? Items { get; set; }
            public List<OrderHistory>? History { get; set; }
        }

        private class OrderItemDto
        {
            public int Id { get; set; }
            public string Kind { get; set; } = string.Empty;
            public int RefId { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
        }

        #endregion
    }
}
