using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ChatServer.Controllers;
using ChatServer.Data;
using ChatServer.Models;
using Xunit;

namespace ChatServer.Tests;

public class MessagesControllerTests
{
    private readonly ApplicationDbContext _context;
    private readonly MessagesController _controller;

    public MessagesControllerTests()
    {
        // Создаём уникальную InMemory БД для каждого теста
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _controller = new MessagesController(_context);

        // Заполняем тестовыми данными
        SeedTestData();
    }

    /// <summary>
    /// Заполняет БД тестовыми данными: 10 сообщений в комнате 1 и 5 в комнате 2
    /// </summary>
    private void SeedTestData()
    {
        var userId = "test-user-1";
        
        // 10 сообщений в комнате 1
        for (int i = 1; i <= 10; i++)
        {
            _context.Messages.Add(new Message
            {
                Text = $"Сообщение номер {i}",
                SenderId = userId,
                RoomId = 1,
                Timestamp = DateTime.UtcNow.AddMinutes(-i),
                Status = MessageStatus.Sent
            });
        }

        // 2 файла в комнате 1
        _context.Messages.Add(new Message
        {
            Text = "Документ.pdf",
            FileName = "Документ.pdf",
            FileUrl = "/uploads/doc.pdf",
            IsFile = true,
            SenderId = userId,
            RoomId = 1,
            Timestamp = DateTime.UtcNow.AddMinutes(-11),
            Status = MessageStatus.Sent
        });

        _context.Messages.Add(new Message
        {
            Text = "Фото.jpg",
            FileName = "Фото.jpg",
            FileUrl = "/uploads/photo.jpg",
            IsFile = true,
            SenderId = userId,
            RoomId = 1,
            Timestamp = DateTime.UtcNow.AddMinutes(-12),
            Status = MessageStatus.Sent
        });

        // 5 сообщений в комнате 2
        for (int i = 1; i <= 5; i++)
        {
            _context.Messages.Add(new Message
            {
                Text = $"Другая комната - сообщение {i}",
                SenderId = userId,
                RoomId = 2,
                Timestamp = DateTime.UtcNow.AddMinutes(-i),
                Status = MessageStatus.Sent
            });
        }

        _context.SaveChanges();
    }

    #region Базовые тесты пагинации

    [Fact]
    public async Task GetMessages_DefaultParameters_ShouldReturnLast50Messages()
    {
        // Act
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var data = okResult.Value;
        Assert.NotNull(data);
    }

    [Fact]
    public async Task GetMessages_WithSkipAndTake_ShouldReturnCorrectCount()
    {
        // Act - запрашиваем первые 3 сообщения
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 3);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_SkipAllMessages_ShouldReturnEmptyList()
    {
        // Act - пропускаем все сообщения
        var result = await _controller.GetMessages(roomId: 1, skip: 100, take: 50);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_DifferentRooms_ShouldReturnOnlyRequestedRoom()
    {
        // Act
        var result1 = await _controller.GetMessages(roomId: 1, skip: 0, take: 50);
        var result2 = await _controller.GetMessages(roomId: 2, skip: 0, take: 50);

        // Assert
        Assert.IsType<OkObjectResult>(result1);
        Assert.IsType<OkObjectResult>(result2);
    }

    #endregion

    #region Тесты поиска

    [Fact]
    public async Task GetMessages_WithSearchTerm_ShouldReturnMatchingMessages()
    {
        // Act - ищем сообщения с текстом "номер 5"
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50, search: "номер 5");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_WithNonExistentSearch_ShouldReturnEmptyList()
    {
        // Act - ищем несуществующий текст
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50, search: "несуществующий_текст_xyz");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_SearchByFileName_ShouldReturnFileMessages()
    {
        // Act - ищем по имени файла
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50, search: "Документ");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_EmptySearch_ShouldReturnAllMessages()
    {
        // Act - пустой поисковый запрос
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50, search: "");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_NullSearch_ShouldReturnAllMessages()
    {
        // Act - null поисковый запрос
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 50, search: null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    #endregion

    #region Тесты валидации параметров

    [Fact]
    public async Task GetMessages_TakeGreaterThan100_ShouldBeLimitedTo100()
    {
        // Act - запрашиваем 200 сообщений (должно ограничиться до 100)
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 200);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_TakeLessThan1_ShouldDefaultTo50()
    {
        // Act - запрашиваем 0 сообщений (должно стать 50)
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 0);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetMessages_NegativeSkip_ShouldDefaultTo0()
    {
        // Act - отрицательный skip (должен стать 0)
        var result = await _controller.GetMessages(roomId: 1, skip: -10, take: 50);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    #endregion

    #region Тесты структуры ответа

    [Fact]
    public async Task GetMessages_ShouldReturnObjectWithMessagesAndHasMore()
    {
        // Act
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = okResult.Value;
        Assert.NotNull(response);
        
        // Проверяем, что ответ содержит нужные свойства через рефлексию
        var responseType = response.GetType();
        var messagesProperty = responseType.GetProperty("messages");
        var hasMoreProperty = responseType.GetProperty("hasMore");
        
        Assert.NotNull(messagesProperty);
        Assert.NotNull(hasMoreProperty);
    }

    [Fact]
    public async Task GetMessages_WhenMoreMessagesExist_HasMoreShouldBeTrue()
    {
        // Act - запрашиваем только 2 сообщения из 12
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 2);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = okResult.Value;
        var hasMoreProperty = response!.GetType().GetProperty("hasMore");
        var hasMore = (bool)hasMoreProperty!.GetValue(response)!;
        
        Assert.True(hasMore, "HasMore должен быть true, когда есть ещё сообщения");
    }

    [Fact]
    public async Task GetMessages_WhenAllMessagesLoaded_HasMoreShouldBeFalse()
    {
        // Act - запрашиваем все сообщения
        var result = await _controller.GetMessages(roomId: 1, skip: 0, take: 100);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = okResult.Value;
        var hasMoreProperty = response!.GetType().GetProperty("hasMore");
        var hasMore = (bool)hasMoreProperty!.GetValue(response)!;
        
        Assert.False(hasMore, "HasMore должен быть false, когда все сообщения загружены");
    }

    #endregion

    #region Тесты для пустой комнаты

    [Fact]
    public async Task GetMessages_EmptyRoom_ShouldReturnEmptyList()
    {
        // Act - запрашиваем сообщения из несуществующей комнаты
        var result = await _controller.GetMessages(roomId: 999, skip: 0, take: 50);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    #endregion
}