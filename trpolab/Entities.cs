using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using trpolab.Exceptions;

namespace trpolab.Entities
{
    /// <summary>
    /// Представляет пользователя системы с аутентификацией и авторизацией
    /// </summary>
    public class User
    {
        private string _login = string.Empty;
        private string _fullName = string.Empty;
        private string _role = string.Empty;

        public string Login
        {
            get => _login;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Логин не может быть пустым", nameof(Login));
                if (value.Length < 3)
                    throw new ValidationException("Логин должен содержать не менее 3 символов", nameof(Login));
                _login = value.Trim();
            }
        }

        public string Password { get; set; } = string.Empty;

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("ФИО не может быть пустым", nameof(FullName));
                _fullName = value.Trim();
            }
        }

        public string Role
        {
            get => _role;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Роль не может быть пустой", nameof(Role));
                _role = value.Trim();
            }
        }

        /// <summary>
        /// Проверяет, имеет ли пользователь роль администратора
        /// </summary>
        public bool IsAdmin() => Role?.Equals("Администратор", StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Проверяет, имеет ли пользователь роль менеджера
        /// </summary>
        public bool IsManager() => Role?.Equals("Менеджер", StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Проверяет, имеет ли пользователь указанную роль
        /// </summary>
        public bool HasRole(string role) => Role?.Equals(role, StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Проверяет валидность сущности пользователя
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Login))
                throw new ValidationException("Логин обязателен", nameof(Login));
            if (string.IsNullOrWhiteSpace(Password))
                throw new ValidationException("Пароль обязателен", nameof(Password));
            if (string.IsNullOrWhiteSpace(FullName))
                throw new ValidationException("ФИО обязательно", nameof(FullName));
            if (string.IsNullOrWhiteSpace(Role))
                throw new ValidationException("Роль обязательна", nameof(Role));
        }
    }

    /// <summary>
    /// Представляет клиента, который может размещать заказы
    /// </summary>
    public class Client
    {
        private string _fullName = string.Empty;
        private string _contacts = string.Empty;

        public int Id { get; set; }

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Имя клиента не может быть пустым", nameof(FullName));
                _fullName = value.Trim();
            }
        }

        public string Contacts
        {
            get => _contacts;
            set => _contacts = value?.Trim() ?? string.Empty;
        }

        [JsonIgnore]
        public List<Order> Orders { get; set; } = new();

        /// <summary>
        /// Получает общую сумму всех заказов клиента
        /// </summary>
        public decimal GetTotalOrdersAmount() => Orders?.Sum(o => o.Amount) ?? 0;

        /// <summary>
        /// Получает количество активных заказов
        /// </summary>
        public int GetActiveOrdersCount() => Orders?.Count(o => o.IsActive()) ?? 0;

        /// <summary>
        /// Проверяет формат email, если контакты содержат email
        /// </summary>
        public bool IsValidEmail()
        {
            if (string.IsNullOrWhiteSpace(Contacts))
                return false;

            var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(Contacts, emailPattern);
        }

        /// <summary>
        /// Проверяет валидность сущности клиента
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(FullName))
                throw new ValidationException("Имя клиента обязательно", nameof(FullName));
        }
    }

    /// <summary>
    /// Представляет сотрудника, работающего в компании
    /// </summary>
    public class Employee
    {
        private string _fullName = string.Empty;
        private string _position = string.Empty;

        public int Id { get; set; }

        public string FullName
        {
            get => _fullName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Имя сотрудника не может быть пустым", nameof(FullName));
                _fullName = value.Trim();
            }
        }

        public string Position
        {
            get => _position;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Должность не может быть пустой", nameof(Position));
                _position = value.Trim();
            }
        }

        public string Contacts { get; set; } = string.Empty;

        /// <summary>
        /// Проверяет валидность сущности сотрудника
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(FullName))
                throw new ValidationException("Имя сотрудника обязательно", nameof(FullName));
            if (string.IsNullOrWhiteSpace(Position))
                throw new ValidationException("Должность обязательна", nameof(Position));
        }
    }

    /// <summary>
    /// Представляет товар, доступный для продажи
    /// </summary>
    public class Product
    {
        private string _article = string.Empty;
        private string _description = string.Empty;
        private decimal _price;

        public int Id { get; set; }

        public string Article
        {
            get => _article;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Артикул не может быть пустым", nameof(Article));
                _article = value.Trim();
            }
        }

        public string Description
        {
            get => _description;
            set => _description = value?.Trim() ?? string.Empty;
        }

        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                    throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
                _price = value;
            }
        }

        public string PhotoPath { get; set; } = string.Empty;

        /// <summary>
        /// Рассчитывает цену со скидкой
        /// </summary>
        public decimal GetDiscountedPrice(decimal discountPercent)
        {
            if (discountPercent < 0 || discountPercent > 100)
                throw new ArgumentException("Скидка должна быть от 0 до 100");
            return Price * (1 - discountPercent / 100);
        }

        /// <summary>
        /// Проверяет валидность сущности товара
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Article))
                throw new ValidationException("Артикул обязателен", nameof(Article));
            if (Price < 0)
                throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
        }

        public override string ToString() => $"{Article} - {Description}";
    }

    /// <summary>
    /// Представляет материал, используемый в производстве
    /// </summary>
    public class Material
    {
        private string _article = string.Empty;
        private int _quantity;
        private decimal _price;

        public int Id { get; set; }

        public string Article
        {
            get => _article;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Артикул не может быть пустым", nameof(Article));
                _article = value.Trim();
            }
        }

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (value < 0)
                    throw new ValidationException("Количество не может быть отрицательным", nameof(Quantity));
                _quantity = value;
            }
        }

        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                    throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
                _price = value;
            }
        }

        /// <summary>
        /// Проверяет наличие материала на складе
        /// </summary>
        public bool IsInStock() => Quantity > 0;

        /// <summary>
        /// Проверяет, является ли остаток материала низким (менее 10)
        /// </summary>
        public bool IsLowStock() => Quantity < 10;

        /// <summary>
        /// Рассчитывает общую стоимость материала на складе
        /// </summary>
        public decimal GetTotalValue() => Quantity * Price;

        /// <summary>
        /// Проверяет валидность сущности материала
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Article))
                throw new ValidationException("Артикул обязателен", nameof(Article));
            if (Quantity < 0)
                throw new ValidationException("Количество не может быть отрицательным", nameof(Quantity));
            if (Price < 0)
                throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
        }

        public override string ToString() => $"{Article} (Qty: {Quantity})";
    }

    /// <summary>
    /// Представляет поставщика материалов
    /// </summary>
    public class Supplier
    {
        private string _name = string.Empty;

        public int Id { get; set; }

        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ValidationException("Имя поставщика не может быть пустым", nameof(Name));
                _name = value.Trim();
            }
        }

        public string Contacts { get; set; } = string.Empty;
        public List<Material> Materials { get; set; } = new();

        /// <summary>
        /// Получает общее количество поставляемых материалов
        /// </summary>
        public int GetMaterialsCount() => Materials?.Count ?? 0;

        /// <summary>
        /// Получает общую стоимость всех материалов
        /// </summary>
        public decimal GetTotalMaterialsValue() => Materials?.Sum(m => m.GetTotalValue()) ?? 0;

        /// <summary>
        /// Проверяет валидность сущности поставщика
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Name))
                throw new ValidationException("Имя поставщика обязательно", nameof(Name));
        }
    }

    /// <summary>
    /// Представляет заказ клиента
    /// </summary>
    public class Order
    {
        private string _status = "Создан";

        public int Id { get; set; }
        public Client Client { get; set; } = null!;
        public List<OrderItem> Items { get; set; } = new();
        public decimal Amount { get; set; }

        public string Status
        {
            get => _status;
            set => _status = value?.Trim() ?? "Создан";
        }

        public Employee Manager { get; set; } = null!;
        public List<OrderHistory> History { get; set; } = new();

        /// <summary>
        /// Пересчитывает сумму заказа на основе его позиций
        /// </summary>
        public void RecalculateAmount()
        {
            Amount = Items?.Sum(x => x.GetTotalPrice()) ?? 0;
        }

        /// <summary>
        /// Добавляет запись в историю изменений статуса
        /// </summary>
        public void AddHistoryEntry(string newStatus, string comment = "")
        {
            if (History == null)
                History = new List<OrderHistory>();

            History.Add(new OrderHistory
            {
                DateTime = DateTime.Now,
                Status = newStatus,
                Comment = comment
            });

            Status = newStatus;
        }

        /// <summary>
        /// Проверяет, можно ли редактировать заказ
        /// </summary>
        public bool CanBeEdited() => Status == "Создан";

        /// <summary>
        /// Проверяет, можно ли передать заказ в производство
        /// </summary>
        public bool CanBeProduced() => Status == "Создан";

        /// <summary>
        /// Проверяет, можно ли произвести отгрузку заказа
        /// </summary>
        public bool CanBeShipped() => Status == "В производстве";

        /// <summary>
        /// Проверяет, является ли заказ активным (не отгружен и не отменен)
        /// </summary>
        public bool IsActive() => Status != "Отгружен" && Status != "Отменен";

        /// <summary>
        /// Проверяет, завершен ли заказ
        /// </summary>
        public bool IsCompleted() => Status == "Отгружен";

        /// <summary>
        /// Получает общее количество позиций в заказе
        /// </summary>
        public int GetItemsCount() => Items?.Sum(i => i.Quantity) ?? 0;

        /// <summary>
        /// Проверяет валидность сущности заказа
        /// </summary>
        public void Validate()
        {
            if (Client == null)
                throw new ValidationException("Клиент обязателен", nameof(Client));
            if (Items == null || Items.Count == 0)
                throw new ValidationException("В заказе должна быть хотя бы одна позиция", nameof(Items));
            if (Manager == null)
                throw new ValidationException("Менеджер обязателен", nameof(Manager));
        }
    }

    /// <summary>
    /// Представляет позицию в заказе
    /// </summary>
    public class OrderItem
    {
        private int _quantity;
        private decimal _price;

        public int Id { get; set; }
        public object Item { get; set; } = null!;

        public int Quantity
        {
            get => _quantity;
            set
            {
                if (value <= 0)
                    throw new ValidationException("Количество должно быть больше нуля", nameof(Quantity));
                _quantity = value;
            }
        }

        public decimal Price
        {
            get => _price;
            set
            {
                if (value < 0)
                    throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
                _price = value;
            }
        }

        /// <summary>
        /// Рассчитывает общую стоимость этой позиции
        /// </summary>
        public decimal GetTotalPrice() => Price * Quantity;

        /// <summary>
        /// Получает наименование позиции
        /// </summary>
        public string GetItemName()
        {
            return Item switch
            {
                Product p => p.Description,
                Material m => m.Article,
                _ => "Неизвестно"
            };
        }

        /// <summary>
        /// Получает тип позиции
        /// </summary>
        public string GetItemType()
        {
            return Item switch
            {
                Product => "Товар",
                Material => "Материал",
                _ => "Неизвестно"
            };
        }

        public override string ToString()
        {
            return $"{GetItemName()} (x{Quantity}) — {GetTotalPrice():C2}";
        }

        /// <summary>
        /// Проверяет валидность сущности позиции заказа
        /// </summary>
        public void Validate()
        {
            if (Item == null)
                throw new ValidationException("Позиция обязательна", nameof(Item));
            if (Quantity <= 0)
                throw new ValidationException("Количество должно быть больше нуля", nameof(Quantity));
            if (Price < 0)
                throw new ValidationException("Цена не может быть отрицательной", nameof(Price));
        }
    }

    /// <summary>
    /// Представляет запись в истории изменений статуса заказа
    /// </summary>
    public class OrderHistory
    {
        public DateTime DateTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;

        /// <summary>
        /// Получает отформатированную дату и время
        /// </summary>
        public string GetFormattedDateTime() => DateTime.ToString("dd.MM.yyyy HH:mm");

        /// <summary>
        /// Получает время, прошедшее с момента создания этой записи
        /// </summary>
        public TimeSpan GetTimeElapsed() => DateTime.Now - DateTime;
    }

    /// <summary>
    /// Представляет производственную задачу для заказа
    /// </summary>
    public class ProductionTask
    {
        private string _workshop = string.Empty;
        private string _stage = string.Empty;
        private string _status = string.Empty;

        public int Id { get; set; }
        public Order Order { get; set; } = null!;

        public string Workshop
        {
            get => _workshop;
            set => _workshop = value?.Trim() ?? string.Empty;
        }

        public string Stage
        {
            get => _stage;
            set => _stage = value?.Trim() ?? string.Empty;
        }

        public string Status
        {
            get => _status;
            set => _status = value?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// Проверяет, завершена ли задача
        /// </summary>
        public bool IsCompleted() => Status == "Завершено";

        /// <summary>
        /// Проверяет, находится ли задача в процессе выполнения
        /// </summary>
        public bool IsInProgress() => Status == "В работе";

        /// <summary>
        /// Проверяет валидность сущности производственной задачи
        /// </summary>
        public void Validate()
        {
            if (Order == null)
                throw new ValidationException("Заказ обязателен", nameof(Order));
            if (string.IsNullOrWhiteSpace(Workshop))
                throw new ValidationException("Цех обязателен", nameof(Workshop));
            if (string.IsNullOrWhiteSpace(Stage))
                throw new ValidationException("Этап обязателен", nameof(Stage));
        }
    }
}

