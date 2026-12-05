# CorpChat (CodeChat) — Корпоративный мессенджер

[![CI](https://github.com/Coosiks/corp-chat/actions/workflows/ci.yml/badge.svg)](https://github.com/Coosiks/corp-chat/actions/workflows/ci.yml)
[![.NET](https://img.shields.io/badge/.NET-10.0-blue?logo=dotnet)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/tests-81%20passing-green?logo=xunit)]()
[![Docker](https://img.shields.io/badge/docker-ready-blue?logo=docker)]()
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

Современный корпоративный мессенджер для безопасной коммуникации в реальном времени. Разработан на платформе ASP.NET Core 10.0 с использованием SignalR для мгновенной доставки сообщений и PostgreSQL в качестве основной базы данных.

## Возможности

### Обмен сообщениями
- **Real-time чат** — мгновенная доставка сообщений через SignalR (WebSocket)
- **Статусы сообщений** — отправлено ✓ / доставлено ✓✓ / прочитано ✓✓
- **Редактирование и удаление** — управление своими сообщениями
- **Infinite scroll** — автоматическая подгрузка истории при прокрутке вверх
- **Поиск по сообщениям** — с подсветкой найденного текста

### Файлы и медиа
- **Загрузка файлов** — документы, изображения, архивы (до 10 МБ)
- **Голосовые сообщения** — запись через WebM/Opus с превью в чате
- **Валидация** — проверка размера и белого списка расширений

### Интерактивность
- **160+ эмодзи** — панель стикеров
- **Реакции на сообщения** — быстрые реакции с tooltip (кто поставил)
- **Индикатор "печатает..."** — отображение статуса набора сообщения

### Видеоконференции
- **Интеграция с Jitsi Meet** — групповые видеозвонки прямо в чате

### Интерфейс
- **Тёмная и светлая темы** — переключение с сохранением в localStorage
- **Адаптивная вёрстка** — Bootstrap 5, поддержка мобильных устройств
- **Фильтры** — все / файлы / голосовые

### Безопасность и администрирование
- **Аутентификация** — ASP.NET Core Identity с хешированием PBKDF2
- **Роли** — Admin и User с разграничением прав
- **Журнал аудита** — логирование действий администраторов
- **Rate Limiting** — защита от спама и DoS-атак
- **XSS-защита** — автоматическое экранирование HTML

### Интерфейс и возможности

- Real-time чат с реакциями, фильтрацией, поиском и Jitsi Meet
- Светлая и тёмная темы оформления
- Управление комнатами и журнал аудита действий администраторов

## Скриншоты

| Комнаты и создание чатов | Чат в реальном времени (светлая тема) |
|---|---|
| ![Комнаты чата](docs/screenshots/rooms.png) | ![Чат — светлая тема](docs/screenshots/chat-light.png) |

| Чат в реальном времени (тёмная тема) | Журнал аудита администратора |
|---|---|
| ![Чат — тёмная тема](docs/screenshots/chat-dark.png) | ![Журнал аудита](docs/screenshots/admin-audit.png) |

## Технологии

| Категория | Технология |
|-----------|-----------|
| **Backend** | ASP.NET Core 10.0, C# |
| **Real-time** | SignalR (WebSocket) |
| **Database** | PostgreSQL 16 + Entity Framework Core (Npgsql); SQLite доступен как опция для автономного локального запуска |
| **Frontend** | Razor Pages, Bootstrap 5, JavaScript |
| **Authentication** | ASP.NET Core Identity |
| **Testing** | xUnit, Moq (81 тест) |
| **DevOps & CI/CD** | Docker, Docker Compose, GitHub Actions |
| **Logging** | Serilog (структурные логи) |

## Установка и запуск

### Вариант 1: Docker (рекомендуется)

Приложение и PostgreSQL 16 запускаются в связке через Docker Compose:

```bash
# Клонируйте репозиторий
git clone https://github.com/Coosiks/corp-chat.git
cd corp-chat

# Запустите сервисы (PostgreSQL + ChatServer)
docker compose up -d --build
```

Откройте браузер: `http://localhost:8080`

**Данные по умолчанию:**
- Администратор создаётся автоматически при первом старте: `admin@company.local` / `Admin123!` (можно переопределить через `Seed__AdminEmail` и `Seed__AdminPassword`).
- ⚠️ **Для production-деплоя** обязательно задайте надёжный пароль через переменные окружения `Seed__AdminEmail` и `Seed__AdminPassword` и смените дефолтный пароль БД в `ConnectionStrings__DefaultConnection`.

### Остановка Docker
```bash
docker compose down
```

### Вариант 2: Локальный запуск (требуется .NET 10.0 SDK)

Для быстрого локального запуска без Docker можно использовать SQLite:

```bash
# Клонируйте репозиторий
git clone https://github.com/Coosiks/corp-chat.git
cd corp-chat/ChatServer

# Запуск с SQLite (без необходимости поднимать PostgreSQL)
dotnet run --Database:Provider=sqlite
```

Откройте браузер: `http://localhost:5022` (или URL, выведенный в консоли).

## Тестирование

Проект покрыт **81 юнит-тестом** с использованием xUnit и Moq.

```bash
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

## Конфигурация

### Выбор провайдера базы данных

В `appsettings.json` или через переменные окружения:

```json
{
  "Database": {
    "Provider": "postgres" // или "sqlite" для локального запуска
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=corpchat;Username=corpchat;Password=corpchat_secret",
    "SqliteConnection": "Data Source=data/chatapp.db"
  }
}
```

### Переменные окружения (Docker)

| Переменная | Описание | По умолчанию в compose |
|-----------|----------|------------------------|
| `Database__Provider` | Провайдер БД (`postgres` / `sqlite`) | `postgres` |
| `ConnectionStrings__DefaultConnection` | Строка подключения к PostgreSQL | `Host=postgres;Port=5432;Database=corpchat;Username=corpchat;Password=corpchat_secret` |
| `ASPNETCORE_ENVIRONMENT` | Среда выполнения | `Production` |
| `ASPNETCORE_URLS` | Привязка портов Kestrel | `http://+:80` |

## Автор

- GitHub: [@Coosiks](https://github.com/Coosiks)
