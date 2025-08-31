namespace Receiver.Configuration;

/// <summary>
/// Настройки для работы с файлами
/// </summary>
public class FileSettings
{
    /// <summary>
    /// Папка для сохранения полученных файлов
    /// </summary>
    public string OutputDirectory { get; set; } = "received_files";
    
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
    
    /// <summary>
    /// Создавать подпапки по дате
    /// </summary>
    public bool CreateDateSubfolders { get; set; } = true;
    
    /// <summary>
    /// Формат подпапок по дате
    /// </summary>
    public string DateSubfolderFormat { get; set; } = "yyyy-MM-dd";
}
