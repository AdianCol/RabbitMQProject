using Receiver.Models;

namespace Receiver.Services;

/// <summary>
/// Интерфейс сервиса для работы с файлами
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Сохраняет файл из сообщения в указанную папку
    /// </summary>
    /// <param name="message">Сообщение с файлом</param>
    /// <returns>True если файл успешно сохранен</returns>
    Task<bool> SaveFileAsync(FileMessage message);
    
    /// <summary>
    /// Проверяет, является ли расширение файла разрешенным
    /// </summary>
    /// <param name="fileName">Имя файла</param>
    /// <returns>True если расширение разрешено</returns>
    bool IsAllowedExtension(string fileName);
    
    /// <summary>
    /// Проверяет размер файла
    /// </summary>
    /// <param name="fileSize">Размер файла в байтах</param>
    /// <returns>True если размер допустим</returns>
    bool IsValidFileSize(long fileSize);
}
