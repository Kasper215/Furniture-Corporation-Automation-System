using System;

namespace trpolab.Exceptions
{
    /// <summary>
    /// Базовое исключение для всех специфичных для приложения исключений
    /// </summary>
    public class ApplicationException : Exception
    {
        public ApplicationException(string message) : base(message) { }
        public ApplicationException(string message, Exception innerException) 
            : base(message, innerException) { }
    }

    /// <summary>
    /// Исключение, возникающее при ошибке валидации данных
    /// </summary>
    public class ValidationException : ApplicationException
    {
        public string? PropertyName { get; }

        public ValidationException(string message, string? propertyName = null) 
            : base(message)
        {
            PropertyName = propertyName;
        }
    }

    /// <summary>
    /// Исключение, возникающее при ошибке сохранения данных
    /// </summary>
    public class DataSaveException : ApplicationException
    {
        public DataSaveException(string message) : base(message) { }
        public DataSaveException(string message, Exception innerException) 
            : base(message, innerException) { }
    }

    /// <summary>
    /// Исключение, возникающее при ошибке загрузки данных
    /// </summary>
    public class DataLoadException : ApplicationException
    {
        public DataLoadException(string message) : base(message) { }
        public DataLoadException(string message, Exception innerException) 
            : base(message, innerException) { }
    }

    /// <summary>
    /// Исключение, возникающее при ошибке аутентификации
    /// </summary>
    public class AuthenticationException : ApplicationException
    {
        public AuthenticationException(string message) : base(message) { }
    }

    /// <summary>
    /// Исключение, возникающее при ошибке авторизации
    /// </summary>
    public class AuthorizationException : ApplicationException
    {
        public string? RequiredRole { get; }

        public AuthorizationException(string message, string? requiredRole = null) 
            : base(message)
        {
            RequiredRole = requiredRole;
        }
    }

    /// <summary>
    /// Исключение, возникающее, если сущность не найдена
    /// </summary>
    public class EntityNotFoundException : ApplicationException
    {
        public string EntityType { get; }
        public object EntityId { get; }

        public EntityNotFoundException(string entityType, object entityId) 
            : base($"{entityType} с ID {entityId} не найден(а)")
        {
            EntityType = entityType;
            EntityId = entityId;
        }
    }
}
