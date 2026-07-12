using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using ChatServer.Data;
using ChatServer.Hubs;
using ChatServer.Models;
using System.Security.Claims;

namespace ChatServer.Tests;

/// <summary>
/// Тестовый наследник ChatHub для возможности установки Context в тестах
/// </summary>
public class TestChatHub : ChatHub
{
    public TestChatHub(ApplicationDbContext context, ILogger<ChatHub> logger)
        : base(context, logger)
    {
    }

    /// <summary>
    /// Публичный метод для установки контекста в тестах
    /// </summary>
    public void SetTestContext(HubCallerContext context)
    {
        Context = context;
    }
}

public class ChatHubTests
{
    private readonly ApplicationDbContext _context;
    private readonly Mock<IHubCallerClients> _mockClients;
    private readonly Mock<IClientProxy> _mockClientProxy;
    private readonly Mock<ILogger<ChatHub>> _mockLogger;
    private readonly TestChatHub _hub;

    public ChatHubTests()
    {
        // Настраиваем InMemory базу данных для каждого теста
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _mockClients = new Mock<IHubCallerClients>();
        _mockClientProxy = new Mock<IClientProxy>();
        _mockLogger = new Mock<ILogger<ChatHub>>();

        // Настраиваем моки для SignalR
        _mockClients.Setup(clients => clients.Group(It.IsAny<string>()))
            .Returns(_mockClientProxy.Object);
        _mockClients.Setup(clients => clients.User(It.IsAny<string>()))
            .Returns(_mockClientProxy.Object);

        // Создаём тестовый хаб
        _hub = new TestChatHub(_context, _mockLogger.Object)
        {
            Clients = _mockClients.Object
        };
    }

    /// <summary>
    /// Вспомогательный метод для установки контекста пользователя
    /// </summary>
    private void SetupHubContext(string userId)
    {
        // Создаём мок HubCallerContext
        var mockContext = new Mock<HubCallerContext>();
        
        // Настраиваем UserIdentifier - это свойство, которое читает Context.UserIdentifier
        mockContext.Setup(x => x.UserIdentifier).Returns(userId);
        mockContext.Setup(x => x.ConnectionId).Returns(Guid.NewGuid().ToString());
        
        // Устанавливаем контекст через тестовый наследник
        _hub.SetTestContext(mockContext.Object);
    }

    #region SendMessage Tests

    [Fact]
    public async Task SendMessage_ValidMessage_ShouldSaveToDatabase()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var text = "Привет, мир!";

        SetupHubContext(userId);

        // Act
        await _hub.SendMessage(roomId, text);

        // Assert
        var messages = await _context.Messages.ToListAsync();
        Assert.Single(messages);
        Assert.Equal(text, messages[0].Text);
        Assert.Equal(userId, messages[0].SenderId);
        Assert.Equal(roomId, messages[0].RoomId);
        Assert.Equal(MessageStatus.Sent, messages[0].Status);
    }

    [Fact]
    public async Task SendMessage_ShouldBroadcastToGroup()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var text = "Тестовое сообщение";

        SetupHubContext(userId);

        // Act
        await _hub.SendMessage(roomId, text);

        // Assert
        _mockClients.Verify(clients => clients.Group(roomId.ToString()), Times.Once);
        _mockClientProxy.Verify(client => client.SendCoreAsync(
            "ReceiveMessage",
            It.IsAny<object?[]>(),
            default), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task SendMessage_EmptyText_ShouldStillSave(string? text)
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;

        SetupHubContext(userId);

        // Act
        await _hub.SendMessage(roomId, text ?? "");

        // Assert
        var messages = await _context.Messages.ToListAsync();
        Assert.Single(messages);
    }

    #endregion

    #region EditMessage Tests

    [Fact]
    public async Task EditMessage_OwnMessage_ShouldUpdateText()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var originalText = "Оригинальный текст";
        var newText = "Отредактированный текст";

        var message = new Message
        {
            Text = originalText,
            SenderId = userId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        SetupHubContext(userId);

        // Act
        await _hub.EditMessage(message.Id, newText);

        // Assert
        var updatedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.Equal(newText, updatedMessage!.Text);
        Assert.True(updatedMessage.IsEdited);
        Assert.NotNull(updatedMessage.EditedAt);
    }

    [Fact]
    public async Task EditMessage_OtherUsersMessage_ShouldNotUpdate()
    {
        // Arrange
        var ownerId = "user-1";
        var editorId = "user-2";
        var roomId = 1;
        var originalText = "Оригинальный текст";
        var newText = "Попытка редактирования";

        var message = new Message
        {
            Text = originalText,
            SenderId = ownerId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        SetupHubContext(editorId);

        // Act
        await _hub.EditMessage(message.Id, newText);

        // Assert
        var unchangedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.Equal(originalText, unchangedMessage!.Text);
        Assert.False(unchangedMessage.IsEdited);
    }

    #endregion

    #region DeleteMessage Tests

    [Fact]
    public async Task DeleteMessage_OwnMessage_ShouldMarkAsDeleted()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;

        var message = new Message
        {
            Text = "Сообщение для удаления",
            SenderId = userId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        SetupHubContext(userId);

        // Act
        await _hub.DeleteMessage(message.Id);

        // Assert
        var deletedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.True(deletedMessage!.IsDeleted);
        Assert.Equal("[Сообщение удалено]", deletedMessage.Text);
    }

    [Fact]
    public async Task DeleteMessage_OtherUsersMessage_ShouldNotDelete()
    {
        // Arrange
        var ownerId = "user-1";
        var deleterId = "user-2";
        var roomId = 1;

        var message = new Message
        {
            Text = "Чужое сообщение",
            SenderId = ownerId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        SetupHubContext(deleterId);

        // Act
        await _hub.DeleteMessage(message.Id);

        // Assert
        var unchangedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.False(unchangedMessage!.IsDeleted);
        Assert.Equal("Чужое сообщение", unchangedMessage.Text);
    }

    #endregion

    #region ToggleReaction Tests

    [Fact]
    public async Task ToggleReaction_AddNewReaction_ShouldSaveToDatabase()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var emoji = "👍";

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        SetupHubContext(userId);

        // Act
        await _hub.ToggleReaction(message.Id, emoji);

        // Assert
        var reactions = await _context.MessageReactions.ToListAsync();
        Assert.Single(reactions);
        Assert.Equal(emoji, reactions[0].Emoji);
        Assert.Equal(userId, reactions[0].UserId);
    }

    [Fact]
    public async Task ToggleReaction_ExistingReaction_ShouldRemove()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var emoji = "❤️";

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        var reaction = new MessageReaction
        {
            MessageId = message.Id,
            UserId = userId,
            Emoji = emoji
        };

        _context.MessageReactions.Add(reaction);
        await _context.SaveChangesAsync();

        SetupHubContext(userId);

        // Act
        await _hub.ToggleReaction(message.Id, emoji);

        // Assert
        var reactions = await _context.MessageReactions.ToListAsync();
        Assert.Empty(reactions);
    }

    [Fact]
    public async Task ToggleReaction_ShouldBroadcastToGroup()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;
        var emoji = "🎉";

        // Сначала создаём комнату, чтобы связь работала
        var room = new Room
        {
            Id = roomId,
            Name = "Test Room"
        };
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        // КРИТИЧНО: Явно получаем Id после сохранения
        var messageId = message.Id;
        Assert.NotEqual(0, messageId); // Проверяем, что Id установился

        SetupHubContext(userId);

        // Act
        await _hub.ToggleReaction(messageId, emoji);

        // Assert
        _mockClients.Verify(clients => clients.Group(roomId.ToString()), Times.Once);
        _mockClientProxy.Verify(client => client.SendCoreAsync(
            "ReactionsUpdated",
            It.IsAny<object?[]>(),
            default), Times.Once);
    }

    #endregion

    #region UpdateMessageStatus Tests

    [Fact]
    public async Task UpdateMessageStatus_FromSentToDelivered_ShouldUpdate()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Status = MessageStatus.Sent,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        // Act
        await _hub.UpdateMessageStatus(message.Id, (int)MessageStatus.Delivered);

        // Assert
        var updatedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.Equal(MessageStatus.Delivered, updatedMessage!.Status);
    }

    [Fact]
    public async Task UpdateMessageStatus_FromDeliveredToRead_ShouldUpdate()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Status = MessageStatus.Delivered,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        // Act
        await _hub.UpdateMessageStatus(message.Id, (int)MessageStatus.Read);

        // Assert
        var updatedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.Equal(MessageStatus.Read, updatedMessage!.Status);
    }

    [Fact]
    public async Task UpdateMessageStatus_DowngradeStatus_ShouldNotUpdate()
    {
        // Arrange
        var userId = "test-user-1";
        var roomId = 1;

        var message = new Message
        {
            Text = "Тест",
            SenderId = userId,
            RoomId = roomId,
            Status = MessageStatus.Read,
            Timestamp = DateTime.UtcNow
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        // Act
        await _hub.UpdateMessageStatus(message.Id, (int)MessageStatus.Delivered);

        // Assert
        var unchangedMessage = await _context.Messages.FindAsync(message.Id);
        Assert.Equal(MessageStatus.Read, unchangedMessage!.Status);
    }

    #endregion
}