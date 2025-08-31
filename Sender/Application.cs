using Microsoft.Extensions.Logging;
using Sender.Services;

namespace Sender;

/// <summary>
/// Основной класс приложения для отправки файлов в RabbitMQ
/// </summary>
public class Application
{
    private readonly ILogger<Application> _logger;
    private readonly IRabbitMQService _rabbitMQService;
    private readonly IFileService _fileService;
    private readonly string _logFilePath;

    public Application(
        ILogger<Application> logger,
        IRabbitMQService rabbitMQService,
        IFileService fileService)
    {
        _logger = logger;
        _rabbitMQService = rabbitMQService;
        _fileService = fileService;
        _logFilePath = Path.Combine("logs", "sender.log");
        
        // Создание папки logs если её нет
        var logsDir = Path.GetDirectoryName(_logFilePath);
        if (!Directory.Exists(logsDir))
        {
            Directory.CreateDirectory(logsDir!);
        }
    }

    /// <summary>
    /// Записывает сообщение в файл лога
    /// </summary>
    private void WriteToLogFile(string message)
    {
        try
        {
            var logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}|{message}{Environment.NewLine}";
            File.AppendAllText(_logFilePath, logEntry);
        }
        catch
        {
            // Игнорирование ошибок записи в лог
        }
    }

    /// <summary>
    /// Запускает приложение
    /// </summary>
    public async Task RunAsync(string[] args)
    {
        var startMessage = "Приложение запущено";
        _logger.LogInformation(startMessage);
        WriteToLogFile($"INFO|{startMessage}");

        try
        {
            // Проверка подключения к RabbitMQ
            if (!await _rabbitMQService.IsConnectedAsync())
            {
                var errorMessage = "Не удалось подключиться к RabbitMQ";
                _logger.LogError(errorMessage);
                WriteToLogFile($"ERROR|{errorMessage}");
                return;
            }

            var connectionMessage = "Подключение к RabbitMQ установлено";
            _logger.LogInformation(connectionMessage);
            WriteToLogFile($"INFO|{connectionMessage}");

            // Показ интерактивного меню
            await ShowInteractiveMenuAsync();
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при выполнении приложения: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
        }
        finally
        {
            var finishMessage = "Приложение завершено";
            _logger.LogInformation(finishMessage);
            WriteToLogFile($"INFO|{finishMessage}");
        }
    }

    /// <summary>
    /// Обрабатывает файл и отправляет его в RabbitMQ
    /// </summary>
    private async Task ProcessFileAsync(string filePath)
    {
        try
        {
            var startMessage = $"Начинаю обработку файла: {filePath}";
            _logger.LogInformation(startMessage);
            WriteToLogFile($"INFO|{startMessage}");

            // Создание сообщения с файлом
            var message = await _fileService.CreateFileMessageAsync(filePath);
            var createdMessage = $"Сообщение создано для файла {message.FileName}";
            _logger.LogInformation(createdMessage);
            WriteToLogFile($"INFO|{createdMessage}");

            // Отправка сообщения в RabbitMQ
            var success = await _rabbitMQService.SendMessageAsync(message);
            
            if (success)
            {
                var successMessage = $"Файл {message.FileName} успешно отправлен в очередь RabbitMQ";
                _logger.LogInformation(successMessage);
                WriteToLogFile($"INFO|{successMessage}");
                
                Console.WriteLine($"Файл '{message.FileName}' успешно отправлен в очередь RabbitMQ");
                Console.WriteLine($"Размер файла: {FormatFileSize(message.FileSize)}");
                Console.WriteLine($"ID сообщения: {message.Id}");
            }
            else
            {
                var errorMessage = $"Не удалось отправить файл {message.FileName} в очередь RabbitMQ";
                _logger.LogError(errorMessage);
                WriteToLogFile($"ERROR|{errorMessage}");
                Console.WriteLine($"Ошибка при отправке файла '{message.FileName}' в очередь RabbitMQ");
            }
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при обработке файла {filePath}: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
            Console.WriteLine($"Ошибка при обработке файла: {ex.Message}");
        }
    }

    /// <summary>
    /// Показывает справку по использованию приложения
    /// </summary>
    private void ShowUsage()
    {
        Console.WriteLine("Sender - Приложение для отправки файлов в RabbitMQ");
        Console.WriteLine();
        Console.WriteLine("Использование:");
        Console.WriteLine("  Sender.exe <путь_к_файлу>");
        Console.WriteLine();
        Console.WriteLine("Примеры:");
        Console.WriteLine("  Sender.exe C:\\Documents\\report.pdf");
        Console.WriteLine("  Sender.exe .\\data\\document.docx");
        Console.WriteLine();
        Console.WriteLine("Поддерживаемые форматы:");
        Console.WriteLine("  Текстовые: .txt");
        Console.WriteLine("  Документы: .pdf, .doc, .docx, .xls, .xlsx");
        Console.WriteLine("  Изображения: .jpg, .png");
        Console.WriteLine();
        Console.WriteLine("Максимальный размер файла: 10 МБ");
    }

    /// <summary>
    /// Показывает интерактивное меню для выбора файла
    /// </summary>
    private async Task ShowInteractiveMenuAsync()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("Sender - Приложение для отправки файлов в RabbitMQ");
            Console.WriteLine(new string('=', 50));
            Console.WriteLine();
            Console.WriteLine("Выберите действие:");
            Console.WriteLine("1. Выбрать файл для отправки");
            Console.WriteLine("2. Выйти из приложения");
            Console.WriteLine();
            Console.Write("Введите номер (1 или 2): ");

            var input = Console.ReadLine()?.Trim();

            switch (input)
            {
                case "1":
                    await SelectAndProcessFileAsync();
                    break;
                case "2":
                    Console.WriteLine("До свидания!");
                    return;
                default:
                    Console.WriteLine("Неверный ввод. Нажмите любую клавишу для продолжения...");
                    Console.ReadKey();
                    break;
            }
        }
    }

    /// <summary>
    /// Открывает диалог выбора файла и обрабатывает выбранный файл
    /// </summary>
    private async Task SelectAndProcessFileAsync()
    {
        try
        {
            Console.WriteLine("Введите полный путь к файлу (например: C:\\Documents\\file.txt):");
            Console.Write("Путь: ");
            
            var filePath = Console.ReadLine()?.Trim();
            
            if (string.IsNullOrEmpty(filePath))
            {
                Console.WriteLine("Путь к файлу не указан. Нажмите любую клавишу для продолжения...");
                Console.ReadKey();
                return;
            }

            if (!File.Exists(filePath))
            {
                Console.WriteLine("Файл не найден по указанному пути. Нажмите любую клавишу для продолжения...");
                Console.ReadKey();
                return;
            }

            Console.WriteLine($"Выбран файл: {filePath}");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();

            await ProcessFileAsync(filePath);
            
            Console.WriteLine("Нажмите любую клавишу для возврата в меню...");
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при выборе файла: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
            Console.WriteLine($"Ошибка: {errorMessage}");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }
    }

    /// <summary>
    /// Форматирует размер файла для отображения
    /// </summary>
    private static string FormatFileSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB" };
        double len = bytes;
        int order = 0;
        
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }

        return $"{len:0.##} {sizes[order]}";
    }
}
