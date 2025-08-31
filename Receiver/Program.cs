using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.Extensions.Logging;
using Receiver.Configuration;
using Receiver.Services;

// Настройка NLog
LogManager.Setup().LoadConfigurationFromFile("nlog.config");

try
{
    var host = CreateHostBuilder(args).Build();
    var app = host.Services.GetRequiredService<Receiver.Application>();
    
    await app.RunAsync(args);
}
catch (Exception ex)
{
    LogManager.GetCurrentClassLogger().Error(ex, "Критическая ошибка в приложении Receiver");
    throw;
}

// Создание хоста приложения с настройкой сервисов
static IHostBuilder CreateHostBuilder(string[] args) =>
    Host.CreateDefaultBuilder(args)
        .ConfigureAppConfiguration((context, config) =>
        {
            config.SetBasePath(Directory.GetCurrentDirectory());
            config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        })
        .ConfigureLogging((context, logging) =>
        {
            logging.ClearProviders();
            logging.AddNLog();
        })
        .ConfigureServices((context, services) =>
        {
            // Конфигурация
            services.Configure<RabbitMQSettings>(
                context.Configuration.GetSection("RabbitMQ"));
            services.Configure<FileSettings>(
                context.Configuration.GetSection("FileSettings"));

            // Сервисы
            services.AddScoped<IRabbitMQService, RabbitMQService>();
            services.AddScoped<IFileService, FileService>();
            services.AddTransient<Receiver.Application>();
        });
