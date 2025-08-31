using Sender.Models;

namespace Sender.Services;

/// <summary>
/// Интерфейс сервиса для работы с RabbitMQ
/// </summary>
public interface IRabbitMQService
{
    /// <summary>
    /// Отправляет сообщение с файлом в очередь
    /// </summary>
    /// <param name="message">Сообщение для отправки</param>
    /// <returns>True если сообщение успешно отправлено</returns>
    Task<bool> SendMessageAsync(FileMessage message);
    
    /// <summary>
    /// Проверяет подключение к RabbitMQ
    /// </summary>
    /// <returns>True если подключение активно</returns>
    Task<bool> IsConnectedAsync();
    
    /// <summary>
    /// Освобождает ресурсы
    /// </summary>
    void Dispose();
}
