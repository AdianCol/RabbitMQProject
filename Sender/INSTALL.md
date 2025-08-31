# Установка и настройка Sender

## Что нужно установить

### 1. .NET 8.0 SDK
- Скачайте с официального сайта Microsoft
- Запустите установщик и следуйте инструкциям
- Перезагрузите компьютер после установки

### 2. RabbitMQ Server
- Сначала установите Erlang OTP с сайта erlang.org
- Затем установите RabbitMQ с сайта rabbitmq.com
- Включите Management Plugin: `rabbitmq-plugins enable rabbitmq_management`

## Настройка RabbitMQ

### 1. Создание пользователя
```
# Создание пользователя
sudo rabbitmqctl add_user fileuser filepassword

# Назначение роли администратора
sudo rabbitmqctl set_user_tags fileuser administrator

# Назначение прав
sudo rabbitmqctl set_permissions -p / fileuser ".*" ".*" ".*"
```

### 2. Создание очереди
```
# Создание очереди
sudo rabbitmqctl declare_queue name=file_queue durable=true
```

### 3. Проверка работы
- Откройте http://localhost:15672
- Войдите используя fileuser/filepassword
- Убедитесь, что очередь file_queue существует

## Установка Sender

### 1. Скачивание проекта
```
git clone <repository-url>
cd Sender
```

### 2. Восстановление зависимостей
```
dotnet restore
```

### 3. Сборка проекта
```
dotnet build
```

### 4. Настройка конфигурации

Создайте файл appsettings.json:

```json
{
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "fileuser",
    "Password": "filepassword",
    "VirtualHost": "/",
    "QueueName": "file_queue",
    "ExchangeName": "file_exchange",
    "RoutingKey": "file.message"
  },
  "FileSettings": {
    "MaxFileSizeMB": 10,
    "AllowedExtensions": [".txt", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".png"]
  }
}
```

### 5. Создание папки для логов
```
mkdir logs
```

## Проверка установки

### 1. Проверка .NET
```
dotnet --version
# Должно показать 8.0.x
```

### 2. Проверка RabbitMQ
```
# Проверка подключения
telnet localhost 5672
```

### 3. Проверка сборки
```
dotnet build
# Должно завершиться без ошибок
```

## Запуск программы

### Первый запуск
```
dotnet run
```

### Сборка исполняемого файла
```
dotnet publish -c Release
```

## Устранение проблем

### Не устанавливается .NET
- Скачайте правильную версию для вашей системы
- Проверьте системные требования

### Не подключается к RabbitMQ
- Убедитесь, что RabbitMQ запущен
- Проверьте настройки в appsettings.json
- Проверьте права пользователя fileuser

### Ошибки сборки
- Проверьте версию .NET: `dotnet --version`
- Очистите кэш: `dotnet clean`
- Восстановите зависимости: `dotnet restore`
