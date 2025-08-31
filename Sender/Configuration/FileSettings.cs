namespace Sender.Configuration;

/// <summary>
/// Настройки для работы с файлами
/// </summary>
public class FileSettings
{
    /// <summary>
    /// Максимальный размер файла в МБ
    /// </summary>
    public int MaxFileSizeMB { get; set; } = 10;
    
    /// <summary>
    /// Разрешенные расширения файлов
    /// </summary>
    public string[] AllowedExtensions { get; set; } = { ".txt", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".png" };
    
    /// <summary>
    /// Максимальный размер файла в байтах
    /// </summary>
    public long MaxFileSizeBytes => MaxFileSizeMB * 1024L * 1024L;
}
