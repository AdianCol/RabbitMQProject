using Sender.Models;

namespace Sender.Services;

/// <summary>
/// Интерфейс сервиса для работы с файлами
/// </summary>
public interface IFileService
{
    /// <summary>
    /// Создает сообщение с файлом
    /// </summary>
    /// <param name="filePath">Путь к файлу</param>
    /// <returns>Сообщение с файлом</returns>
    Task<FileMessage> CreateFileMessageAsync(string filePath);
    
    /// <summary>
    /// Проверяет валидность файла
    /// </summary>
    /// <param name="filePath">Путь к файлу</param>
    /// <returns>True если файл валиден</returns>
    Task<bool> ValidateFileAsync(string filePath);
    
    /// <summary>
    /// Получает MIME-тип файла по расширению
    /// </summary>
    /// <param name="filePath">Путь к файлу</param>
    /// <returns>MIME-тип файла</returns>
    string GetContentType(string filePath);
}
