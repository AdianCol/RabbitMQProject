using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sender.Configuration;
using Sender.Models;

namespace Sender.Services;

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

    /// <inheritdoc/>
    public async Task<FileMessage> CreateFileMessageAsync(string filePath)
    {
        try
        {
            if (!await ValidateFileAsync(filePath))
            {
                throw new InvalidOperationException($"Файл {filePath} не прошел валидацию");
            }

            var fileInfo = new FileInfo(filePath);
            var fileContent = await File.ReadAllBytesAsync(filePath);
            var base64Content = Convert.ToBase64String(fileContent);

            var message = new FileMessage
            {
                FileName = fileInfo.Name,
                FileContent = base64Content,
                ContentType = GetContentType(filePath),
                FileSize = fileInfo.Length,
                CreatedAt = DateTime.UtcNow,
                Metadata = new Dictionary<string, string>
                {
                    { "OriginalPath", filePath },
                    { "FileExtension", fileInfo.Extension },
                    { "LastModified", fileInfo.LastWriteTimeUtc.ToString("O") }
                }
            };

            _logger.LogInformation("Создано сообщение для файла {FileName} размером {FileSize} байт", 
                message.FileName, message.FileSize);

            return message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании сообщения для файла {FilePath}", filePath);
            throw;
        }
    }

    /// <inheritdoc/>
    public Task<bool> ValidateFileAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                _logger.LogWarning("Путь к файлу пустой или null");
                return Task.FromResult(false);
            }

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Файл {FilePath} не существует", filePath);
                return Task.FromResult(false);
            }

            var fileInfo = new FileInfo(filePath);
            var extension = fileInfo.Extension.ToLowerInvariant();

            // Проверка расширения файла
            if (!_settings.AllowedExtensions.Contains(extension))
            {
                _logger.LogWarning("Расширение файла {Extension} не разрешено. Разрешенные: {AllowedExtensions}", 
                    extension, string.Join(", ", _settings.AllowedExtensions));
                return Task.FromResult(false);
            }

            // Проверка размера файла
            if (fileInfo.Length > _settings.MaxFileSizeBytes)
            {
                _logger.LogWarning("Размер файла {FileSize} байт превышает максимально допустимый {MaxSize} байт", 
                    fileInfo.Length, _settings.MaxFileSizeBytes);
                return Task.FromResult(false);
            }

            _logger.LogDebug("Файл {FilePath} прошел валидацию", filePath);
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при валидации файла {FilePath}", filePath);
            return Task.FromResult(false);
        }
    }

    /// <inheritdoc/>
    public string GetContentType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        
        return extension switch
        {
            ".txt" => "text/plain",
            ".pdf" => "application/pdf",
            ".doc" => "application/msword",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".xls" => "application/vnd.ms-excel",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }
}
