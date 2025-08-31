using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Receiver.Configuration;
using Receiver.Models;

namespace Receiver.Services;

/// <summary>
/// Сервис для работы с файлами
/// </summary>
public class FileService : IFileService
{
    private readonly ILogger<FileService> _logger;
    private readonly FileSettings _settings;

    public FileService(
        ILogger<FileService> logger,
        IOptions<FileSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Сохраняет файл из сообщения в указанную папку
    /// </summary>
    public async Task<bool> SaveFileAsync(FileMessage message)
    {
        try
        {
            // Проверка валидности файла
            if (!IsValidFileSize(message.FileSize))
            {
                _logger.LogWarning("Файл {FileName} превышает максимальный размер {MaxSize} МБ", 
                    message.FileName, _settings.MaxFileSizeMB);
                return false;
            }

            if (!IsAllowedExtension(message.FileName))
            {
                _logger.LogWarning("Расширение файла {FileName} не разрешено", message.FileName);
                return false;
            }

            // Определение пути для сохранения
            var outputPath = GetOutputPath(message.FileName);
            
            // Создание директории если её нет
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
                _logger.LogInformation("Создана директория: {Directory}", directory);
            }

            // Декодирование содержимого файла из base64
            var fileBytes = Convert.FromBase64String(message.FileContent);
            
            // Сохранение файла
            await File.WriteAllBytesAsync(outputPath, fileBytes);
            
            _logger.LogInformation("Файл {FileName} успешно сохранен в {Path}", 
                message.FileName, outputPath);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при сохранении файла {FileName}", message.FileName);
            return false;
        }
    }

    /// <summary>
    /// Проверяет, является ли расширение файла разрешенным
    /// </summary>
    public bool IsAllowedExtension(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return false;
        }

        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return _settings.AllowedExtensions.Contains(extension);
    }

    /// <summary>
    /// Проверяет размер файла
    /// </summary>
    public bool IsValidFileSize(long fileSize)
    {
        return fileSize > 0 && fileSize <= _settings.MaxFileSizeBytes;
    }

    /// <summary>
    /// Определяет путь для сохранения файла
    /// </summary>
    private string GetOutputPath(string fileName)
    {
        var basePath = _settings.OutputDirectory;
        
        if (_settings.CreateDateSubfolders)
        {
            var dateFolder = DateTime.Now.ToString(_settings.DateSubfolderFormat);
            basePath = Path.Combine(basePath, dateFolder);
        }

        // Генерация уникального имени файла если файл с таким именем уже существует
        var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var counter = 1;
        var outputPath = Path.Combine(basePath, fileName);

        while (File.Exists(outputPath))
        {
            var newFileName = $"{fileNameWithoutExt}_{counter}{extension}";
            outputPath = Path.Combine(basePath, newFileName);
            counter++;
        }

        return outputPath;
    }
}
