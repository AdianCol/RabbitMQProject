using Receiver.Models;

namespace Receiver.Services;

/// <summary>
/// Интерфейс сервиса для работы с RabbitMQ
/// </summary>
public interface IRabbitMQService
{
    /// <summary>
    /// Начинает прослушивание очереди для получения сообщений
    /// </summary>
    /// <param name="messageHandler">Обработчик полученных сообщений</param>
    /// <returns>Task для асинхронного выполнения</returns>
    Task StartListeningAsync(Func<FileMessage, Task<bool>> messageHandler);
    
    /// <summary>
    /// Останавливает прослушивание очереди
    /// </summary>
    Task StopListeningAsync();
    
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
