using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;
using System.Security.Claims;

namespace ChatServer.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(ApplicationDbContext context, ILogger<ChatHub> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task JoinRoom(int roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, roomId.ToString());
        var user = await _context.Users.FindAsync(Context.UserIdentifier);
        await Clients.Group(roomId.ToString()).SendAsync("UserJoined", user?.FullName ?? user?.UserName ?? "Unknown");
        _logger.LogInformation("Пользователь {UserId} присоединился к комнате {RoomId}", Context.UserIdentifier, roomId);
    }

    public async Task LeaveRoom(int roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId.ToString());
        var user = await _context.Users.FindAsync(Context.UserIdentifier);
        await Clients.Group(roomId.ToString()).SendAsync("UserLeft", user?.FullName ?? user?.UserName ?? "Unknown");
    }

    public async Task SendMessage(int roomId, string text)
    {
        var user = await _context.Users.FindAsync(Context.UserIdentifier);
        var message = new Message
        {
            Text = text,
            Timestamp = DateTime.UtcNow,
            SenderId = Context.UserIdentifier,
            RoomId = roomId,
            Status = MessageStatus.Sent
        };
        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        await Clients.Group(roomId.ToString()).SendAsync("ReceiveMessage",
            user?.FullName ?? user?.UserName ?? "Unknown",
            message.Text, message.Timestamp, null, null, false, false,
            message.Id, message.SenderId, (int)message.Status);

        _logger.LogInformation("Сообщение {MessageId} отправлено в комнату {RoomId}", message.Id, roomId);
    }

    public async Task UpdateMessageStatus(int messageId, int status)
    {
        var message = await _context.Messages.FindAsync(messageId);
        if (message == null || message.Status >= (MessageStatus)status) return;

        message.Status = (MessageStatus)status;
        await _context.SaveChangesAsync();

        await Clients.User(message.SenderId!)
            .SendAsync("MessageStatusUpdated", messageId, status);
    }


    public async Task ToggleReaction(int messageId, string emoji)
    {
        var userId = Context.UserIdentifier;
        var existing = await _context.MessageReactions
            .FirstOrDefaultAsync(r => r.MessageId == messageId && r.UserId == userId && r.Emoji == emoji);

        if (existing != null)
        {
            _context.MessageReactions.Remove(existing);
            _logger.LogInformation("Реакция {Emoji} удалена с сообщения {MessageId}", emoji, messageId);
        }
        else
        {
            _context.MessageReactions.Add(new MessageReaction
            {
                MessageId = messageId,
                UserId = userId ?? string.Empty,
                Emoji = emoji
            });
            _logger.LogInformation("Реакция {Emoji} добавлена к сообщению {MessageId}", emoji, messageId);
        }

        await _context.SaveChangesAsync();

        var message = await _context.Messages.Include(m => m.Room).FirstOrDefaultAsync(m => m.Id == messageId);
        if (message != null)
        {
            // ШАГ 1: Получаем все реакции для сообщения
            var allReactions = await _context.MessageReactions
                .Include(r => r.User)
                .Where(r => r.MessageId == messageId)
                .Select(r => new
                {
                    r.Emoji,
                    UserName = r.User != null ? (r.User.FullName ?? r.User.UserName ?? "Unknown") : "Unknown"
                })
                .ToListAsync();

            // ШАГ 2: Группируем в памяти
            var reactions = allReactions
                .GroupBy(r => r.Emoji)
                .Select(g => new
                {
                    Emoji = g.Key,
                    Count = g.Count(),
                    Users = g.Select(r => r.UserName).Distinct().ToList()
                })
                .ToList();

            await Clients.Group(message.RoomId.ToString())
                .SendAsync("ReactionsUpdated", messageId, reactions);
        }
    }

    public async Task OnUserTyping(int roomId)
    {
        var user = await _context.Users.FindAsync(Context.UserIdentifier);
        await Clients.OthersInGroup(roomId.ToString()).SendAsync("UserTyping", user?.FullName ?? user?.UserName ?? "Unknown");
    }

    public async Task EditMessage(int messageId, string newText)
    {
        var message = await _context.Messages.FindAsync(messageId);
        if (message != null && message.SenderId == Context.UserIdentifier)
        {
            message.Text = newText;
            message.IsEdited = true;
            message.EditedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await Clients.Group(message.RoomId.ToString()).SendAsync("MessageEdited", messageId, newText);
            _logger.LogInformation("Сообщение {MessageId} отредактировано", messageId);
        }
    }

    public async Task DeleteMessage(int messageId)
    {
        var message = await _context.Messages.FindAsync(messageId);
        if (message != null && message.SenderId == Context.UserIdentifier)
        {
            message.IsDeleted = true;
            message.Text = "[Сообщение удалено]";
            await _context.SaveChangesAsync();
            await Clients.Group(message.RoomId.ToString()).SendAsync("MessageDeleted", messageId);
            _logger.LogInformation("Сообщение {MessageId} удалено", messageId);
        }
    }
}