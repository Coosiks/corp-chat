# CorpChat — Корпоративный мессенджер

[![.NET](https://img.shields.io/badge/.NET-10.0-blue?logo=dotnet)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/tests-81%20passing-green?logo=xunit)]()
[![Docker](https://img.shields.io/badge/docker-ready-blue?logo=docker)]()
[![License](https://img.shields.io/badge/license-MIT-green)]()

Современный корпоративный мессенджер для безопасной коммуникации в реальном времени. Разработан на платформе ASP.NET Core 10.0 с использованием SignalR для мгновенной доставки сообщений.


## Возможности

### Обмен сообщениями
- **Real-time чат** — мгновенная доставка сообщений через SignalR (WebSocket)
- **Статусы сообщений** — отправлено ✓ / доставлено ✓✓ / прочитано ✓✓ (синие)
- **Редактирование и удаление** — управление своими сообщениями
- **Infinite scroll** — автоматическая подгрузка истории при прокрутке вверх
- **Поиск по сообщениям** — с подсветкой найденного текста

### Файлы и медиа
- **Загрузка файлов** — документы, изображения, архивы (до 10 МБ)
- **Голосовые сообщения** — запись через WebM/Opus с превью в чате
- **Валидация** — проверка размера и белого списка расширений

### Интерактивность
- **160+ эмодзи** — большая панель стикеров
- **Реакции на сообщения** — 15 быстрых реакций с tooltip (кто поставил)
- **Индикатор "печатает..."** — показывает, кто набирает сообщение

### Видеоконференции
- **Интеграция с Jitsi Meet** — групповые видеозвонки прямо в чате

### Интерфейс
- **Тёмная и светлая темы** — переключение с сохранением в localStorage
- **Адаптивная вёрстка** — Bootstrap 5, работает на мобильных устройствах
- **Удобные фильтры** — все / файлы / голосовые

### Безопасность и администрирование
- **Аутентификация** — ASP.NET Core Identity с хешированием PBKDF2
- **Роли** — Admin и User с разграничением прав
- **Журнал аудита** — логирование всех действий администраторов
- **Rate Limiting** — защита от спама и DoS-атак
- **XSS-защита** — автоматическое экранирование HTML

## Технологии

| Категория | Технология |
|-----------|-----------|
| **Backend** | ASP.NET Core 10.0, C# |
| **Real-time** | SignalR (WebSocket) |
| **Database** | SQLite + Entity Framework Core |
| **Frontend** | Razor Pages, Bootstrap 5, JavaScript |
| **Authentication** | ASP.NET Core Identity |
| **Testing** | xUnit, Moq (81 тест) |
| **DevOps** | Docker, Docker Compose |
| **Logging** | Serilog (структурные логи) |
| **IDE** | Visual Studio Code |

## Установка и запуск

### Вариант 1: Локальный запуск (требуется .NET 10.0 SDK)

```bash
# Клонируйте репозиторий
git clone https://github.com/Coociks/corp-chat.git
cd corp-chat

# Восстановите зависимости
cd ChatServer
dotnet restore

# Запустите приложение
dotnet run
```

Откройте браузер: `http://localhost:5022`

### Вариант 2: Docker (рекомендуется)

```bash
# Клонируйте репозиторий
git clone https://github.com/Coociks/corp-chat.git
cd corp-chat

# Запустите контейнеры
docker compose up -d
```

Откройте браузер: `http://localhost:8080`

**Данные для первого входа:**
- Email: `admin@corpchat.local`
- Пароль: `Admin123!`

### Остановка Docker
```bash
docker compose down
```

## Тестирование

Проект покрыт **81 юнит-тестом** с использованием xUnit и Moq.

```bash
cd ChatServer.Tests
dotnet test
```

### Покрытие тестами

| Компонент | Количество тестов |
|-----------|-------------------|
| FileService | 20 тестов |
| ChatHub | 15 тестов |
| MessagesController | 16 тестов |
| AuditService | 14 тестов |
| Модели данных | 16 тестов |
| **Итого** | **81 тест** |

## Структура проекта

```
CorpChat/
├── ChatServer/                    # Основное приложение
│   ├── Controllers/               # API контроллеры
│   │   ├── FilesController.cs     # Загрузка файлов
│   │   └── MessagesController.cs  # Пагинация и поиск
│   ├── Hubs/
│   │   └── ChatHub.cs             # SignalR хаб
│   ├── Models/                    # Модели данных
│   │   ├── ApplicationUser.cs
│   │   ├── Message.cs
│   │   ├── MessageReaction.cs
│   │   ├── Room.cs
│   │   └── AuditLog.cs
│   ├── Services/                  # Бизнес-логика
│   │   ├── FileService.cs
│   │   └── AuditService.cs
│   ├── Pages/                     # Razor Pages
│   │   ├── Rooms/Chat.cshtml      # Интерфейс чата
│   │   └── Admin/                 # Админ-панель
│   ├── Data/
│   │   └── ApplicationDbContext.cs
│   ├── Migrations/                # EF Core миграции
│   ├── wwwroot/                   # Статические файлы
│   ├── Dockerfile                 # Docker образ
│   └── Program.cs                 # Точка входа
├── ChatServer.Tests/              # Юнит-тесты
│   ├── ChatHubTests.cs
│   ├── MessagesControllerTests.cs
│   ├── AuditServiceTests.cs
│   └── MessageModelTests.cs
├── docker-compose.yml             # Оркестрация контейнеров
└── README.md
```

## Конфигурация

### Переменные окружения (Docker)

| Переменная | Описание | По умолчанию |
|-----------|----------|--------------|
| `ASPNETCORE_ENVIRONMENT` | Среда выполнения | `Production` |
| `ConnectionStrings__DefaultConnection` | Строка подключения к БД | `Data Source=/app/data/chatapp.db` |

### Настройки приложения (`appsettings.json`)

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

## Roadmap

- [ ] WebRTC видеозвонки без внешних сервисов
- [ ] Push-уведомления (Web Push API)
- [ ] Двухфакторная аутентификация (2FA)
- [ ] Шифрование сообщений end-to-end
- [ ] Мобильное приложение (MAUI)
- [ ] Интеграция с LDAP/AD

## Автор
 
- GitHub: [@Coociks](https://github.com/Coociks)

---
