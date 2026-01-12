# Описание Архитектуры Программного Обеспечения (SDD)
**Проект:** Furniture Corp Automation System  
**Версия документа:** 2.0 (Detailed)  
**Дата:** 12.01.2026

## 1. Введение
Настоящий документ содержит детальное описание архитектуры, структур данных и алгоритмов системы автоматизации мебельного производства "Furniture Corp".

---

## 2. Обзор Архитектуры

### 2.1 Концептуальная Схема
Система реализует трехуровневую архитектуру (3-Tier Architecture) в рамках монолитного desktop-приложения:

```mermaid
graph TD
    subgraph Presentation_Layer [Слой Представления]
        UI[Windows Forms GUI]
        Forms[Form Classes: Main, Login, Orders...]
    end

    subgraph Domain_Layer [Слой Бизнес-логики]
        Entities[Business Entities: User, Order...]
        Logic[Validation & Calculating Logic]
    end

    subgraph Data_Layer [Слой Данных]
        Repo[DataRepository (Singleton/Static)]
        FileIO[JSON File I/O]
    end

    UI --> Repo
    Forms --> Entities
    Repo --> Entities
    Repo --> FileIO
```

### 2.2 Технологический Стек
*   **Платформа:** .NET 8.0 (Windows Desktop)
*   **UI Framework:** Windows Forms
*   **Формат данных:** JSON (`System.Text.Json`)
*   **Логирование:** Кастомная реализация в файл (File Logger)

---

## 3. Проектирование Доменной Модели (Domain Model)

### 3.1 Диаграмма Классов
Ниже представлена UML-диаграмма основных сущностей системы и их связей.

```mermaid
classDiagram
    class User {
        +int Id
        +string Login
        +string Password
        +string FullName
        +string Role
        +bool IsAdmin()
        +bool IsManager()
        +Validate()
    }

    class Client {
        +int Id
        +string FullName
        +string Contacts
        +List~Order~ Orders
        +decimal GetTotalOrdersAmount()
    }

    class Order {
        +int Id
        +string Status
        +decimal Amount
        +DateTime CreatedAt
        +RecalculateAmount()
        +AddHistoryEntry()
    }

    class OrderItem {
        +int Id
        +int Quantity
        +decimal Price
        +object Item
        +decimal GetTotalPrice()
    }

    class Product {
        +string Article
        +string Description
        +decimal Price
    }

    class Material {
        +string Article
        +int Quantity
        +decimal Price
        +bool IsLowStock()
    }

    class Supplier {
        +string Name
        +List~Material~ Materials
    }

    Client "1" -- "*" Order : Places
    Order "1" *-- "*" OrderItem : Contains
    Order "*" -- "1" User : ManagedBy
    OrderItem o-- Product : References
    OrderItem o-- Material : References
    Supplier "1" -- "*" Material : Supplies
```

### 3.2 Детальное Описание Сущностей

#### 3.2.1 Order (Заказ)
Центральная сущность системы.
*   **Поля:**
    *   `Items`: Список позиций (`List<OrderItem>`).
    *   `History`: Журнал изменения статусов (`List<OrderHistory>`).
    *   `Manager`: Ссылка на сотрудника, ответственного за заказ.
*   **Ключевые методы:**
    *   `RecalculateAmount()`: Суммирует стоимость всех позиций.
    *   `CheckStatus()`: Проверяет возможность перехода на следующий этап (Создан -> В работе).

#### 3.2.2 User (Пользователь)
*   **Безопасность:** Пароль хранится в хешированном виде (PBKDF2/BCrypt).
*   **Роли:** "Администратор", "Менеджер", "Оператор".

---

## 4. Проектирование Слоя Данных (Data Layer)

### 4.1 Класс DataRepository
Реализует паттерн **Repository**. Предоставляет единую точку доступа к данным.

| Метод | Описание | Асинхронность |
| :--- | :--- | :--- |
| `LoadAllAsync()` | Загружает все JSON файлы в память. Восстанавливает связи (DTO -> Objects). | ✅ Да |
| `SaveAllAsync()` | Сериализует данные в JSON. Создает резервную копию перед записью. | ✅ Да |
| `AuthenticateUser(login, password)` | Проверяет учетные данные. Поддерживает миграцию хешей. | ❌ Нет |
| `InitTestData()` | Генерирует набор тестовых данных при первом запуске. | ❌ Нет |

### 4.2 Схема Хранения (JSON Schema)
Данные хранятся в папке `./data/`.

**Пример структуры `orders.json` (DTO):**
```json
[
  {
    "Id": 1,
    "ClientId": 105,
    "ManagerId": 2,
    "Status": "В работе",
    "Items": [
      {
        "Id": 10,
        "Kind": "Product",  // Тип сущности (Product/Material)
        "RefId": 55,        // ID товара
        "Quantity": 2,
        "Price": 15000.00
      }
    ]
  }
]
```
*Примечание: Использование DTO необходимо для разрыва циклических ссылок при сериализации.*

---

## 5. Динамическое Поведение (Sequence Diagrams)

### 5.1 Процесс Аутентификации
Пользователь вводит логин/пароль в `LoginForm`.

```mermaid
sequenceDiagram
    actor U as Пользователь
    participant UI as LoginForm
    participant Repo as DataRepository

    U->>UI: Ввод логина/пароля
    UI->>Repo: AuthenticateUser(login, pass)
    Repo->>Repo: Найти пользователя
    alt Пользователь не найден
        Repo-->>UI: return null
        UI-->>U: Ошибка "Неверный логин"
    else Пользователь найден
        Repo->>Repo: VerifyPassword(pass, hash)
        alt Пароль неверен
             Repo-->>UI: return null
             UI-->>U: Ошибка "Неверный пароль"
        else Пароль верен
             Repo-->>UI: return User
             UI->>UI: Установить CurrentUser
             UI-->>U: Открыть MainMenu
        end
    end
```

### 5.2 Создание Заказа
Менеджер создает заказ из формы `OrderForm`.

```mermaid
sequenceDiagram
    actor M as Менеджер
    participant Form as OrderForm
    participant Ord as Order
    participant Repo as DataRepository

    M->>Form: Нажать "Новый заказ"
    Form->>Ord: new Order()
    M->>Form: Выбрать Клиента
    Form->>Ord: SetClient(client)
    loop Добавление товаров
        M->>Form: Добавить Товар (Product)
        Form->>Ord: Items.Add(new OrderItem)
        Ord->>Ord: RecalculateAmount()
    end
    M->>Form: Нажать "Сохранить"
    Form->>Repo: Orders.Add(Ord)
    Form->>Repo: SaveAllAsync()
    Repo-->>Form: OK
    Form-->>M: "Заказ №123 создан"
```

---

## 6. Интерфейс и Навигация
Карта навигации приложения:

*   **Login Form** (Точка входа)
    *   -> **Main Menu** (Form1)
        *   -> **Clients Form** (Список клиентов)
             *   -> Client Edit Dialog
        *   -> **Orders Form** (Список заказов)
             *   -> Order Edit Dialog
        *   -> **Inventory Form** (Склад)
        *   -> **Settings Form**
        *   -> **Reports Form**
        *   -> **Help** (F1 - CHM, F2 - Web)

---

## 7. Обработка Ошибок и Логирование
Все исключения в слое данных логируются через статический класс `Logging.Logger`.

**Формат лога (`log.txt`):**
`[YYYY-MM-DD HH:mm:ss] [LEVEL] Message {ExceptionStack}`

Levels:
- INFO: Обычные операции (Запуск, Вход пользователя).
- WARNING: Ошибки ввода (Неверный пароль).
- ERROR: Системные сбои (Ошибка записи файла).
    