namespace Receiver.Configuration;

/// <summary>
/// Настройки подключения к RabbitMQ
/// </summary>
public class RabbitMQSettings
{
    /// <summary>
    /// Имя хоста
    /// </summary>
    public string HostName { get; set; } = "localhost";
    
    /// <summary>
    /// Порт
    /// </summary>
    public int Port { get; set; } = 5672;
    
    /// <summary>
    /// Имя пользователя
    /// </summary>
    public string UserName { get; set; } = "guest";
    
    /// <summary>
    /// Пароль
    /// </summary>
    public string Password { get; set; } = "guest";
    
    /// <summary>
    /// Виртуальный хост
    /// </summary>
    public string VirtualHost { get; set; } = "/";
    
    /// <summary>
    /// Имя очереди
    /// </summary>
    public string QueueName { get; set; } = "file_queue";
    
    /// <summary>
    /// Имя обмена
    /// </summary>
    public string ExchangeName { get; set; } = "file_exchange";
    
    /// <summary>
    /// Ключ маршрутизации
    /// </summary>
    public string RoutingKey { get; set; } = "file.message";
}
