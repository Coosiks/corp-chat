using Xunit;
using ChatServer.Models;

namespace ChatServer.Tests;

/// <summary>
/// Тесты для моделей данных (Message, Room, ApplicationUser)
/// </summary>
public class MessageModelTests
{
    #region Message Status Tests

    [Fact]
    public void Message_DefaultStatus_ShouldBeSent()
    {
        // Arrange & Act
        var message = new Message();

        // Assert
        Assert.Equal(MessageStatus.Sent, message.Status);
    }

    [Fact]
    public void MessageStatus_ShouldHaveCorrectValues()
    {
        // Assert
        Assert.Equal(0, (int)MessageStatus.Sent);
        Assert.Equal(1, (int)MessageStatus.Delivered);
        Assert.Equal(2, (int)MessageStatus.Read);
    }

    [Fact]
    public void MessageStatus_ShouldBeConvertibleToInt()
    {
        // Arrange
        var status = MessageStatus.Read;

        // Act
        var intValue = (int)status;

        // Assert
        Assert.Equal(2, intValue);
    }

    [Fact]
    public void MessageStatus_ShouldBeConvertibleFromInt()
    {
        // Arrange
        var intValue = 1;

        // Act
        var status = (MessageStatus)intValue;

        // Assert
        Assert.Equal(MessageStatus.Delivered, status);
    }

    #endregion

    #region Message Default Values Tests

    [Fact]
    public void Message_DefaultValues_ShouldBeCorrect()
    {
        // Arrange & Act
        var message = new Message();

        // Assert
        Assert.Equal(string.Empty, message.Text);
        Assert.False(message.IsFile);
        Assert.False(message.IsVoice);
        Assert.False(message.IsEdited);
        Assert.False(message.IsDeleted);
        Assert.Null(message.EditedAt);
        Assert.Null(message.FileName);
        Assert.Null(message.FileUrl);
        Assert.Null(message.FileSize);
        Assert.Null(message.SenderId);
    }

    [Fact]
    public void Message_CanSetAllProperties()
    {
        // Arrange
        var message = new Message
        {
            Id = 1,
            Text = "Тестовое сообщение",
            Timestamp = DateTime.UtcNow,
            SenderId = "user-1",
            RoomId = 1,
            FileName = "test.pdf",
            FileUrl = "/uploads/test.pdf",
            FileSize = 1024,
            IsFile = true,
            IsVoice = false,
            IsEdited = true,
            IsDeleted = false,
            Status = MessageStatus.Delivered,
            EditedAt = DateTime.UtcNow
        };

        // Assert
        Assert.Equal(1, message.Id);
        Assert.Equal("Тестовое сообщение", message.Text);
        Assert.Equal("user-1", message.SenderId);
        Assert.Equal(1, message.RoomId);
        Assert.Equal("test.pdf", message.FileName);
        Assert.Equal("/uploads/test.pdf", message.FileUrl);
        Assert.Equal(1024, message.FileSize);
        Assert.True(message.IsFile);
        Assert.False(message.IsVoice);
        Assert.True(message.IsEdited);
        Assert.False(message.IsDeleted);
        Assert.Equal(MessageStatus.Delivered, message.Status);
        Assert.NotNull(message.EditedAt);
    }

    #endregion

    #region Room Tests

    [Fact]
    public void Room_DefaultValues_ShouldBeCorrect()
    {
        // Arrange & Act
        var room = new Room();

        // Assert
        Assert.Equal(string.Empty, room.Name);
        Assert.Null(room.Password);
    }

    [Fact]
    public void Room_WithPassword_ShouldBePrivate()
    {
        // Arrange
        var room = new Room
        {
            Name = "Приватная комната",
            Password = "secret123"
        };

        // Assert
        Assert.NotNull(room.Password);
        Assert.Equal("secret123", room.Password);
    }

    [Fact]
    public void Room_WithoutPassword_ShouldBePublic()
    {
        // Arrange
        var room = new Room
        {
            Name = "Публичная комната",
            Password = null
        };

        // Assert
        Assert.Null(room.Password);
    }

    #endregion

    #region MessageReaction Tests

    [Fact]
    public void MessageReaction_DefaultCreatedAt_ShouldBeRecent()
    {
        // Arrange
        var beforeCreate = DateTime.UtcNow;

        // Act
        var reaction = new MessageReaction();

        // Assert
        var afterCreate = DateTime.UtcNow;
        Assert.InRange(reaction.CreatedAt, beforeCreate.AddSeconds(-1), afterCreate.AddSeconds(1));
    }

    [Fact]
    public void MessageReaction_CanSetAllProperties()
    {
        // Arrange
        var reaction = new MessageReaction
        {
            Id = 1,
            MessageId = 10,
            UserId = "user-1",
            Emoji = "👍",
            CreatedAt = DateTime.UtcNow
        };

        // Assert
        Assert.Equal(1, reaction.Id);
        Assert.Equal(10, reaction.MessageId);
        Assert.Equal("user-1", reaction.UserId);
        Assert.Equal("👍", reaction.Emoji);
    }

    #endregion

    #region ApplicationUser Tests

    [Fact]
    public void ApplicationUser_CanSetCustomProperties()
    {
        // Arrange
        var user = new ApplicationUser
        {
            FullName = "Иванов Иван Иванович",
            PhoneNumber = "+7 (999) 123-45-67"
        };

        // Assert
        Assert.Equal("Иванов Иван Иванович", user.FullName);
        Assert.Equal("+7 (999) 123-45-67", user.PhoneNumber);
    }

    [Fact]
    public void ApplicationUser_NullableProperties_ShouldAcceptNull()
    {
        // Arrange
        var user = new ApplicationUser
        {
            FullName = null,
            PhoneNumber = null
        };

        // Assert
        Assert.Null(user.FullName);
        Assert.Null(user.PhoneNumber);
    }

    #endregion

    #region AuditLog Tests

    [Fact]
    public void AuditLog_DefaultTimestamp_ShouldBeRecent()
    {
        // Arrange
        var beforeCreate = DateTime.UtcNow;

        // Act
        var log = new AuditLog();

        // Assert
        var afterCreate = DateTime.UtcNow;
        Assert.InRange(log.Timestamp, beforeCreate.AddSeconds(-1), afterCreate.AddSeconds(1));
    }

    [Fact]
    public void AuditLog_CanSetAllProperties()
    {
        // Arrange
        var timestamp = DateTime.UtcNow;
        var log = new AuditLog
        {
            Id = 1,
            UserId = "admin-1",
            Action = "DELETE_USER",
            Details = "Удалён пользователь с ID user-123",
            Timestamp = timestamp
        };

        // Assert
        Assert.Equal(1, log.Id);
        Assert.Equal("admin-1", log.UserId);
        Assert.Equal("DELETE_USER", log.Action);
        Assert.Equal("Удалён пользователь с ID user-123", log.Details);
        Assert.Equal(timestamp, log.Timestamp);
    }

    #endregion
}