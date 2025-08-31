using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Sender.Configuration;
using Sender.Models;

namespace Sender.Services;

/// <summary>
/// Сервис для работы с RabbitMQ
/// </summary>
public class RabbitMQService : IRabbitMQService, IDisposable
{
    private readonly ILogger<RabbitMQService> _logger;
    private readonly RabbitMQSettings _settings;
    private IConnection? _connection;
    private IModel? _channel;
    private readonly object _lockObject = new();
    private bool _disposed;

    public RabbitMQService(
        ILogger<RabbitMQService> logger,
        IOptions<RabbitMQSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Инициализирует подключение к RabbitMQ
    /// </summary>
    private void InitializeConnection()
    {
        if (_connection?.IsOpen == true && _channel?.IsOpen == true)
            return;

        lock (_lockObject)
        {
            if (_connection?.IsOpen == true && _channel?.IsOpen == true)
                return;

            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _settings.HostName,
                    Port = _settings.Port,
                    UserName = _settings.UserName,
                    Password = _settings.Password,
                    VirtualHost = _settings.VirtualHost,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };

                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();

                // Объявляем exchange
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

                // Привязка очереди к exchange
                _channel.QueueBind(
                    queue: _settings.QueueName,
                    exchange: _settings.ExchangeName,
                    routingKey: _settings.RoutingKey);

                _logger.LogInformation("Подключение к RabbitMQ установлено успешно");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при подключении к RabbitMQ");
                throw;
            }
        }
    }

    /// <inheritdoc/>
    public Task<bool> SendMessageAsync(FileMessage message)
    {
        try
        {
            InitializeConnection();

            if (_channel?.IsOpen != true)
            {
                _logger.LogError("Канал RabbitMQ не открыт");
                return Task.FromResult(false);
            }

            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = message.Id.ToString();
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            properties.ContentType = "application/json";

            _channel.BasicPublish(
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Сообщение с файлом {FileName} успешно отправлено в очередь. ID: {MessageId}", 
                message.FileName, message.Id);

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отправке сообщения в RabbitMQ");
            return Task.FromResult(false);
        }
    }

    /// <inheritdoc/>
    public Task<bool> IsConnectedAsync()
    {
        try
        {
            InitializeConnection();
            return Task.FromResult(_connection?.IsOpen == true && _channel?.IsOpen == true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            _channel?.Close();
            _channel?.Dispose();
            _connection?.Close();
            _connection?.Dispose();
        }

        _disposed = true;
    }
}
