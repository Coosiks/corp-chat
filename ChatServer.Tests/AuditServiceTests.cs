using Microsoft.EntityFrameworkCore;
using Xunit;
using ChatServer.Data;
using ChatServer.Models;
using ChatServer.Services;

namespace ChatServer.Tests;

/// <summary>
/// Тесты для сервиса аудита действий администраторов
/// </summary>
public class AuditServiceTests
{
    private readonly ApplicationDbContext _context;
    private readonly AuditService _auditService;

    public AuditServiceTests()
    {
        // Создаём уникальную InMemory БД для каждого теста
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        
        // ИСПРАВЛЕНО: AuditService принимает только ApplicationDbContext
        _auditService = new AuditService(_context);
    }

    #region Базовые тесты логирования

    [Fact]
    public async Task LogAsync_ValidData_ShouldSaveToDatabase()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "CREATE_ROOM";
        var details = "Создана комната 'Общая'";

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal(userId, logs[0].UserId);
        Assert.Equal(action, logs[0].Action);
        Assert.Equal(details, logs[0].Details);
    }

    [Fact]
    public async Task LogAsync_ShouldSetCorrectTimestamp()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "DELETE_USER";
        var details = "Удалён пользователь 'Иванов'";
        var beforeLog = DateTime.UtcNow;

        // Act
        await _auditService.LogAsync(userId, action, details);
        var afterLog = DateTime.UtcNow;

        // Assert
        var log = await _context.AuditLogs.FirstAsync();
        Assert.InRange(log.Timestamp, beforeLog.AddSeconds(-1), afterLog.AddSeconds(1));
    }

    [Fact]
    public async Task LogAsync_MultipleLogs_ShouldSaveAll()
    {
        // Arrange
        var logs = new[]
        {
            ("user-1", "CREATE_ROOM", "Создана комната 1"),
            ("user-2", "EDIT_ROOM", "Изменена комната 1"),
            ("user-1", "DELETE_ROOM", "Удалена комната 1"),
            ("admin", "CHANGE_ROLE", "Роль изменена для user-3")
        };

        // Act
        foreach (var (userId, action, details) in logs)
        {
            await _auditService.LogAsync(userId, action, details);
        }

        // Assert
        var savedLogs = await _context.AuditLogs.ToListAsync();
        Assert.Equal(4, savedLogs.Count);
    }

    #endregion

    #region Тесты с пустыми значениями

    [Fact]
    public async Task LogAsync_EmptyAction_ShouldStillSave()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "";
        var details = "Тестовое действие";

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal("", logs[0].Action);
    }

    [Fact]
    public async Task LogAsync_EmptyDetails_ShouldSave()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "TEST_ACTION";
        var details = "";

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal("", logs[0].Details);
    }

    #endregion

    #region Тесты типичных административных действий

    [Theory]
    [InlineData("CREATE_ROOM")]
    [InlineData("EDIT_ROOM")]
    [InlineData("DELETE_ROOM")]
    [InlineData("CHANGE_ROLE")]
    [InlineData("DELETE_USER")]
    [InlineData("BAN_USER")]
    public async Task LogAsync_CommonAdminActions_ShouldSaveCorrectly(string action)
    {
        // Arrange
        var userId = "admin-user";
        var details = $"Действие {action} выполнено";

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal(action, logs[0].Action);
    }

    [Fact]
    public async Task LogAsync_LongDetails_ShouldSaveCompletely()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "LONG_ACTION";
        var details = new string('A', 1000); // Длинная строка

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal(1000, logs[0].Details?.Length);
    }

    [Fact]
    public async Task LogAsync_SpecialCharactersInDetails_ShouldSaveCorrectly()
    {
        // Arrange
        var userId = "test-user-1";
        var action = "SPECIAL_ACTION";
        var details = "Детали с символами: <script>alert('xss')</script> & \"кавычки\" 'одинарные'";

        // Act
        await _auditService.LogAsync(userId, action, details);

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Single(logs);
        Assert.Equal(details, logs[0].Details);
    }

    #endregion

    #region Тесты сохранения UserId

    [Fact]
    public async Task LogAsync_DifferentUsers_ShouldSaveCorrectUserId()
    {
        // Arrange & Act
        await _auditService.LogAsync("user-1", "ACTION_1", "Details 1");
        await _auditService.LogAsync("user-2", "ACTION_2", "Details 2");
        await _auditService.LogAsync("user-3", "ACTION_3", "Details 3");

        // Assert
        var logs = await _context.AuditLogs.OrderBy(l => l.Timestamp).ToListAsync();
        Assert.Equal(3, logs.Count);
        Assert.Equal("user-1", logs[0].UserId);
        Assert.Equal("user-2", logs[1].UserId);
        Assert.Equal("user-3", logs[2].UserId);
    }

    [Fact]
    public async Task LogAsync_SameUserMultipleActions_ShouldSaveAll()
    {
        // Arrange & Act
        await _auditService.LogAsync("admin-1", "CREATE_ROOM", "Room 1");
        await _auditService.LogAsync("admin-1", "EDIT_ROOM", "Room 1 edited");
        await _auditService.LogAsync("admin-1", "DELETE_ROOM", "Room 1 deleted");

        // Assert
        var logs = await _context.AuditLogs.ToListAsync();
        Assert.Equal(3, logs.Count);
        Assert.All(logs, log => Assert.Equal("admin-1", log.UserId));
    }

    #endregion
}