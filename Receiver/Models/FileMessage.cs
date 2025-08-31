namespace Receiver.Models;

/// <summary>
/// Модель сообщения с файлом для получения из RabbitMQ
/// </summary>
public class FileMessage
{
    /// <summary>
    /// Уникальный идентификатор сообщения
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>
    /// Имя файла
    /// </summary>
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>
    /// Содержимое файла в base64
    /// </summary>
    public string FileContent { get; set; } = string.Empty;
    
    /// <summary>
    /// MIME-тип файла
    /// </summary>
    public string ContentType { get; set; } = string.Empty;
    
    /// <summary>
    /// Размер файла в байтах
    /// </summary>
    public long FileSize { get; set; }
    
    /// <summary>
    /// Время создания сообщения
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Дополнительные метаданные
    /// </summary>
    public Dictionary<string, string> Metadata { get; set; } = new();
}
