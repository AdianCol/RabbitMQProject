# Установка и настройка RabbitMQ сервера

## Пункт 1 задания: Установка RabbitMQ

### 1.1 Установка Erlang OTP

RabbitMQ написан на языке Erlang, поэтому сначала нужно установить Erlang OTP.

#### Windows
1. Скачайте Erlang OTP с сайта erlang.org
2. Выберите версию 24.0 или выше
3. Запустите установщик и следуйте инструкциям
4. Перезагрузите компьютер после установки

#### macOS
```
# Используя Homebrew
brew install erlang

# Или скачайте с официального сайта
```

#### Linux (Ubuntu/Debian)
```
# Добавление репозитория Erlang
wget https://packages.erlang-solutions.com/erlang-solutions_2.0_all.deb
sudo dpkg -i erlang-solutions_2.0_all.deb
sudo apt-get update

# Установка Erlang
sudo apt-get install esl-erlang
```

### 1.2 Установка RabbitMQ

#### Windows
1. Скачайте RabbitMQ с сайта rabbitmq.com
2. Выберите версию для Windows
3. Запустите установщик и следуйте инструкциям
4. RabbitMQ будет установлен как служба Windows

#### macOS
```
# Используя Homebrew
brew install rabbitmq

# Запуск службы
brew services start rabbitmq
```

#### Linux (Ubuntu/Debian)
```
# Добавление репозитория RabbitMQ
curl -fsSL https://github.com/rabbitmq/signing-keys/releases/download/2.0/rabbitmq-release-signing-key.asc | sudo apt-key add -
echo "deb https://dl.bintray.com/rabbitmq/debian $(lsb_release -sc) main" | sudo tee /etc/apt/sources.list.d/rabbitmq.list

# Установка
sudo apt-get update
sudo apt-get install rabbitmq-server

# Запуск службы
sudo systemctl start rabbitmq-server
sudo systemctl enable rabbitmq-server
```

### 1.3 Включение веб-интерфейса (Management Plugin)

Веб-интерфейс RabbitMQ позволяет управлять очередями, пользователями и следить за сообщениями.

#### Windows
```
# Откройте командную строку от имени администратора
cd "C:\Program Files\RabbitMQ Server\rabbitmq_server-3.x.x\sbin"
rabbitmq-plugins enable rabbitmq_management
```

#### macOS/Linux
```
# Включение Management Plugin
sudo rabbitmq-plugins enable rabbitmq_management
```

### 1.4 Создание пользователя для работы с очередью

По умолчанию RabbitMQ создает пользователя guest с паролем guest, но для работы рекомендуется создать отдельного пользователя.

#### Через командную строку
```
# Создание пользователя
sudo rabbitmqctl add_user fileuser filepassword

# Назначение роли администратора
sudo rabbitmqctl set_user_tags fileuser administrator

# Назначение прав на виртуальный хост
sudo rabbitmqctl set_permissions -p / fileuser ".*" ".*" ".*"
```

#### Через веб-интерфейс
1. Откройте браузер и перейдите по адресу: http://localhost:15672
2. Войдите используя guest/guest
3. Перейдите в раздел "Admin" -> "Users"
4. Нажмите "Add user"
5. Введите:
   - Username: fileuser
   - Password: filepassword
   - Tags: administrator
6. Нажмите "Add user"
7. Перейдите в раздел "Admin" -> "Users" -> "fileuser" -> "Permissions"
8. Нажмите "Set permission" для виртуального хоста /

### 1.5 Настройка очереди

#### Через веб-интерфейс
1. Откройте http://localhost:15672
2. Войдите используя созданного пользователя
3. Перейдите в раздел "Queues"
4. Нажмите "Add a new queue"
5. Настройте очередь:
   - Name: file_queue
   - Durability: Durable (сохраняется после перезапуска)
   - Auto delete: No
   - Arguments: оставьте пустым
6. Нажмите "Add queue"

#### Через командную строку
```
# Создание очереди
sudo rabbitmqctl declare_queue name=file_queue durable=true
```

### 1.6 Проверка установки

#### Проверка статуса службы
```
# Windows (через службы)
services.msc
# Найдите "RabbitMQ" и убедитесь, что служба запущена

# Linux/macOS
sudo systemctl status rabbitmq-server
# Или
brew services list | grep rabbitmq
```

#### Проверка веб-интерфейса
1. Откройте http://localhost:15672
2. Войдите используя созданного пользователя
3. Убедитесь, что видите:
   - Overview (обзор системы)
   - Connections (подключения)
   - Channels (каналы)
   - Exchanges (обмены)
   - Queues (очереди)
   - Admin (управление)

#### Проверка портов
```
# Проверка AMQP порта (5672)
telnet localhost 5672

# Проверка веб-интерфейса (15672)
telnet localhost 15672
```

## Конфигурация для программ

После установки обновите файлы appsettings.json в обеих программах:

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
  }
}
```

## Устранение проблем

### Ошибка "Connection refused"
- Убедитесь, что RabbitMQ служба запущена
- Проверьте, что порт 5672 не заблокирован файрволом

### Ошибка "Access refused"
- Проверьте правильность имени пользователя и пароля
- Убедитесь, что у пользователя есть права на виртуальный хост

### Веб-интерфейс недоступен
- Убедитесь, что Management Plugin включен
- Проверьте, что порт 15672 не заблокирован

## Следующие шаги

После успешной установки RabbitMQ:
1. Запустите программу Sender для отправки файлов
2. Проверьте сообщения в веб-интерфейсе RabbitMQ
3. Запустите программу Receiver для получения файлов
4. Убедитесь, что файлы успешно передаются через очередь
