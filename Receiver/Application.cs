using Microsoft.Extensions.Logging;
using Receiver.Services;

namespace Receiver;

/// <summary>
/// Основной класс приложения для получения файлов из RabbitMQ
/// </summary>
public class Application
{
    private readonly ILogger<Application> _logger;
    private readonly IRabbitMQService _rabbitMQService;
    private readonly IFileService _fileService;
    private readonly string _logFilePath;
    private bool _isRunning = false;

    public Application(
        ILogger<Application> logger,
        IRabbitMQService rabbitMQService,
        IFileService fileService)
    {
        _logger = logger;
        _rabbitMQService = rabbitMQService;
        _fileService = fileService;
        _logFilePath = Path.Combine("logs", "receiver.log");
        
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
        var startMessage = "Приложение Receiver запущено";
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
            var finishMessage = "Приложение Receiver завершено";
            _logger.LogInformation(finishMessage);
            WriteToLogFile($"INFO|{finishMessage}");
        }
    }

    /// <summary>
    /// Обработчик сообщений из RabbitMQ
    /// </summary>
    private async Task<bool> HandleMessageAsync(Models.FileMessage message)
    {
        try
        {
            var startMessage = $"Обрабатываю сообщение: {message.Id} - {message.FileName}";
            _logger.LogInformation(startMessage);
            WriteToLogFile($"INFO|{startMessage}");

            // Сохранение файла
            var success = await _fileService.SaveFileAsync(message);
            
            if (success)
            {
                var successMessage = $"Файл {message.FileName} успешно сохранен";
                _logger.LogInformation(successMessage);
                WriteToLogFile($"INFO|{successMessage}");
                
                Console.WriteLine($"Файл '{message.FileName}' успешно сохранен");
                Console.WriteLine($"   Размер: {FormatFileSize(message.FileSize)}");
                Console.WriteLine($"   ID: {message.Id}");
                Console.WriteLine($"   Время: {message.CreatedAt:yyyy-MM-dd HH:mm:ss}");
                
                return true;
            }
            else
            {
                var errorMessage = $"Не удалось сохранить файл {message.FileName}";
                _logger.LogError(errorMessage);
                WriteToLogFile($"ERROR|{errorMessage}");
                
                Console.WriteLine($"Ошибка при сохранении файла '{message.FileName}'");
                
                return false;
            }
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при обработке сообщения {message.Id}: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
            
            Console.WriteLine($"Ошибка при обработке сообщения: {ex.Message}");
            
            return false;
        }
    }

    /// <summary>
    /// Показывает справку по использованию приложения
    /// </summary>
    private void ShowUsage()
    {
        Console.WriteLine("Receiver - Приложение для получения файлов из RabbitMQ");
        Console.WriteLine();
        Console.WriteLine("Использование:");
        Console.WriteLine("  Receiver.exe");
        Console.WriteLine();
        Console.WriteLine("Функции:");
        Console.WriteLine("  - Прослушивание очереди RabbitMQ");
        Console.WriteLine("  - Автоматическое сохранение полученных файлов");
        Console.WriteLine("  - Логирование всех операций");
        Console.WriteLine();
        Console.WriteLine("Поддерживаемые форматы:");
        Console.WriteLine("  Текстовые: .txt");
        Console.WriteLine("  Документы: .pdf, .doc, .docx, .xls, .xlsx");
        Console.WriteLine("  Изображения: .jpg, .png");
        Console.WriteLine();
        Console.WriteLine("Максимальный размер файла: 10 МБ");
    }

    /// <summary>
    /// Показывает интерактивное меню для управления приложением
    /// </summary>
    private async Task ShowInteractiveMenuAsync()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("Receiver - Приложение для получения файлов из RabbitMQ");
            Console.WriteLine(new string('=', 55));
            Console.WriteLine();
            Console.WriteLine("Выберите действие:");
            Console.WriteLine("1. Начать прослушивание очереди");
            Console.WriteLine("2. Остановить прослушивание");
            Console.WriteLine("3. Показать статус");
            Console.WriteLine("4. Показать справку");
            Console.WriteLine("5. Выйти из приложения");
            Console.WriteLine();
            Console.Write("Введите номер (1-5): ");

            var input = Console.ReadLine()?.Trim();

            switch (input)
            {
                case "1":
                    await StartListeningAsync();
                    break;
                case "2":
                    await StopListeningAsync();
                    break;
                case "3":
                    ShowStatus();
                    break;
                case "4":
                    ShowUsage();
                    Console.WriteLine("Нажмите любую клавишу для продолжения...");
                    Console.ReadKey();
                    break;
                case "5":
                    if (_isRunning)
                    {
                        await StopListeningAsync();
                    }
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
    /// Начинает прослушивание очереди
    /// </summary>
    private async Task StartListeningAsync()
    {
        if (_isRunning)
        {
            Console.WriteLine("Прослушивание уже запущено!");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
            return;
        }

        try
        {
            Console.WriteLine("Запуск прослушивания очереди...");
            
            await _rabbitMQService.StartListeningAsync(HandleMessageAsync);
            _isRunning = true;
            
            var successMessage = "Прослушивание очереди запущено успешно";
            _logger.LogInformation(successMessage);
            WriteToLogFile($"INFO|{successMessage}");
            
            Console.WriteLine("Прослушивание очереди запущено!");
            Console.WriteLine("   Ожидаю сообщения...");
            Console.WriteLine("   Нажмите любую клавишу для возврата в меню...");
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при запуске прослушивания: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
            
            Console.WriteLine($"Ошибка при запуске прослушивания: {ex.Message}");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }
    }

    /// <summary>
    /// Останавливает прослушивание очереди
    /// </summary>
    private async Task StopListeningAsync()
    {
        if (!_isRunning)
        {
            Console.WriteLine("Прослушивание не запущено!");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
            return;
        }

        try
        {
            Console.WriteLine("Остановка прослушивания очереди...");
            
            await _rabbitMQService.StopListeningAsync();
            _isRunning = false;
            
            var successMessage = "Прослушивание очереди остановлено";
            _logger.LogInformation(successMessage);
            WriteToLogFile($"INFO|{successMessage}");
            
            Console.WriteLine("Прослушивание очереди остановлено!");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }
        catch (Exception ex)
        {
            var errorMessage = $"Ошибка при остановке прослушивания: {ex.Message}";
            _logger.LogError(ex, errorMessage);
            WriteToLogFile($"ERROR|{errorMessage}");
            
            Console.WriteLine($"Ошибка при остановке прослушивания: {ex.Message}");
            Console.WriteLine("Нажмите любую клавишу для продолжения...");
            Console.ReadKey();
        }
    }

    /// <summary>
    /// Показывает текущий статус приложения
    /// </summary>
    private void ShowStatus()
    {
        Console.WriteLine("Статус приложения Receiver");
        Console.WriteLine(new string('-', 30));
        Console.WriteLine($"Прослушивание очереди: {(_isRunning ? "Запущено" : "Остановлено")}");
        Console.WriteLine($"Подключение к RabbitMQ: {(_rabbitMQService.IsConnectedAsync().Result ? "Активно" : "Неактивно")}");
        Console.WriteLine($"Время работы: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine();
        Console.WriteLine("Нажмите любую клавишу для продолжения...");
        Console.ReadKey();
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
