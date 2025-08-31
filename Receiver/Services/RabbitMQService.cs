using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Receiver.Configuration;
using Receiver.Models;

namespace Receiver.Services;

/// <summary>
/// Сервис для работы с RabbitMQ
/// </summary>
public class RabbitMQService : IRabbitMQService, IDisposable
{
    private readonly ILogger<RabbitMQService> _logger;
    private readonly RabbitMQSettings _settings;
    private IConnection? _connection;
    private IModel? _channel;
    private EventingBasicConsumer? _consumer;
    private string? _consumerTag;
    private bool _isListening = false;

    public RabbitMQService(
        ILogger<RabbitMQService> logger,
        IOptions<RabbitMQSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Проверяет подключение к RabbitMQ
    /// </summary>
    public async Task<bool> IsConnectedAsync()
    {
        try
        {
            if (_connection?.IsOpen == true)
            {
                return true;
            }

            await ConnectAsync();
            return _connection?.IsOpen == true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке подключения к RabbitMQ");
            return false;
        }
    }

    /// <summary>
    /// Начинает прослушивание очереди для получения сообщений
    /// </summary>
    public async Task StartListeningAsync(Func<FileMessage, Task<bool>> messageHandler)
    {
        try
        {
            if (_isListening)
            {
                _logger.LogWarning("Прослушивание уже запущено");
                return;
            }

            await ConnectAsync();
            SetupQueue();
            SetupConsumer(messageHandler);

            _isListening = true;
            _logger.LogInformation("Прослушивание очереди {QueueName} запущено", _settings.QueueName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при запуске прослушивания очереди");
            throw;
        }
    }

        /// <summary>
    /// Останавливает прослушивание очереди
    /// </summary>
    public Task StopListeningAsync()
    {
        try
        {
            if (!_isListening)
            {
                return Task.CompletedTask;
            }

            if (_channel?.IsOpen == true && !string.IsNullOrEmpty(_consumerTag))
            {
                try
                {
                    _channel.BasicCancel(_consumerTag);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ошибка при отмене потребителя");
                }
                _channel.Close();
            }

            _isListening = false;
            _logger.LogInformation("Прослушивание очереди остановлено");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при остановке прослушивания очереди");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Устанавливает подключение к RabbitMQ
    /// </summary>
    private Task ConnectAsync()
    {
        if (_connection?.IsOpen == true)
        {
            return Task.CompletedTask;
        }

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _logger.LogInformation("Подключение к RabbitMQ установлено: {Host}:{Port}", 
                _settings.HostName, _settings.Port);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при подключении к RabbitMQ");
            throw;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Настраивает очередь
    /// </summary>
    private void SetupQueue()
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("Канал не инициализирован");
        }

        // Объявляем обмен
        _channel.ExchangeDeclare(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false);

        // Объявляем очередь
        _channel.QueueDeclare(
            queue: _settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);

        // Привязка очереди к обмену
        _channel.QueueBind(
            queue: _settings.QueueName,
            exchange: _settings.ExchangeName,
            routingKey: _settings.RoutingKey);

        // Настройка QoS
        _channel.BasicQos(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false);
    }

    /// <summary>
    /// Настраивает потребителя сообщений
    /// </summary>
    private void SetupConsumer(Func<FileMessage, Task<bool>> messageHandler)
    {
        if (_channel == null)
        {
            throw new InvalidOperationException("Канал не инициализирован");
        }

        _consumer = new EventingBasicConsumer(_channel);
        
        _consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var deliveryTag = ea.DeliveryTag;

            try
            {
                _logger.LogInformation("Получено сообщение: {DeliveryTag}", deliveryTag);

                // Десериализация сообщения
                var fileMessage = JsonSerializer.Deserialize<FileMessage>(message);
                if (fileMessage == null)
                {
                    _logger.LogError("Не удалось десериализовать сообщение");
                    _channel.BasicAck(deliveryTag, false);
                    return;
                }

                // Обработка сообщения
                var success = await messageHandler(fileMessage);
                
                if (success)
                {
                    _channel.BasicAck(deliveryTag, false);
                    _logger.LogInformation("Сообщение {DeliveryTag} успешно обработано", deliveryTag);
                }
                else
                {
                    _channel.BasicNack(deliveryTag, false, true);
                    _logger.LogWarning("Сообщение {DeliveryTag} не удалось обработать, возвращено в очередь", deliveryTag);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке сообщения {DeliveryTag}", deliveryTag);
                
                // Возврат сообщения в очередь для повторной обработки
                _channel.BasicNack(deliveryTag, false, true);
            }
        };

        // Начало потребления сообщений
        _consumerTag = _channel.BasicConsume(
            queue: _settings.QueueName,
            autoAck: false,
            consumer: _consumer);

        _logger.LogInformation("Потребитель зарегистрирован с тегом: {ConsumerTag}", _consumerTag);
    }

    /// <summary>
    /// Освобождает ресурсы
    /// </summary>
    public void Dispose()
    {
        try
        {
            _channel?.Close();
            _connection?.Close();
            _channel?.Dispose();
            _connection?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при освобождении ресурсов RabbitMQ");
        }
    }
}
