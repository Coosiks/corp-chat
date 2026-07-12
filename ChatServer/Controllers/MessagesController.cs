// Controllers/MessagesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;

namespace ChatServer.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MessagesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MessagesController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Получение сообщений комнаты с пагинацией и поиском.
    /// Запрос разделён на несколько этапов для совместимости с SQLite 
    /// (избегает операции SQL APPLY, которая не поддерживается).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetMessages(
        [FromQuery] int roomId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        [FromQuery] string? search = null)
    {
        // Ограничиваем параметры пагинации
        if (take > 100) take = 100;
        if (take < 1) take = 50;
        if (skip < 0) skip = 0;

        // Базовый запрос: сообщения указанной комнаты с данными отправителя
        var query = _context.Messages
            .Include(m => m.Sender)
            .Where(m => m.RoomId == roomId);

        // Применяем фильтр поиска, если он задан
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.ToLower();
            query = query.Where(m =>
                m.Text.ToLower().Contains(searchTerm) ||
                (m.FileName != null && m.FileName.ToLower().Contains(searchTerm)));
        }

        // ШАГ 1: Получаем сообщения с пагинацией (без реакций)
        var messages = await query
            .OrderByDescending(m => m.Timestamp)
            .Skip(skip)
            .Take(take)
            .OrderBy(m => m.Timestamp)
            .Select(m => new
            {
                m.Id,
                m.Text,
                m.Timestamp,
                m.SenderId,
                SenderName = m.Sender != null
                    ? (m.Sender.FullName ?? m.Sender.UserName ?? "Unknown")
                    : "Unknown",
                m.RoomId,
                m.FileName,
                m.FileUrl,
                m.FileSize,
                m.IsFile,
                m.IsVoice,
                m.IsEdited,
                m.IsDeleted,
                Status = (int)m.Status
            })
            .ToListAsync();

        // ШАГ 2: Собираем ID полученных сообщений для загрузки реакций
        var messageIds = messages.Select(m => m.Id).ToList();

        // ШАГ 3: Если сообщений нет — сразу возвращаем пустой результат
        if (messageIds.Count == 0)
        {
            var hasMoreEmpty = await query
                .OrderByDescending(m => m.Timestamp)
                .Skip(skip + take)
                .AnyAsync();

            return Ok(new { messages = new List<object>(), hasMore = hasMoreEmpty });
        }

        // ШАГ 4: Получаем все реакции для этих сообщений отдельным запросом
        var allReactions = await _context.MessageReactions
            .Include(r => r.User)
            .Where(r => messageIds.Contains(r.MessageId))
            .Select(r => new
            {
                r.MessageId,
                r.Emoji,
                UserName = r.User != null
                    ? (r.User.FullName ?? r.User.UserName ?? "Unknown")
                    : "Unknown"
            })
            .ToListAsync();

        // ШАГ 5: Группируем реакции в памяти (не в SQL!)
        // Это обходит ограничение SQLite с операцией APPLY
        var reactionsByMessage = allReactions
            .GroupBy(r => new { r.MessageId, r.Emoji })
            .Select(g => new
            {
                MessageId = g.Key.MessageId,
                Emoji = g.Key.Emoji,
                Count = g.Count(),
                Users = g.Select(r => r.UserName).Distinct().ToList()
            })
            .GroupBy(r => r.MessageId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => (dynamic)new { r.Emoji, r.Count, r.Users }).ToList()
            );

        // ШАГ 6: Проверяем, есть ли ещё сообщения для бесконечной прокрутки
        var hasMore = await query
            .OrderByDescending(m => m.Timestamp)
            .Skip(skip + take)
            .AnyAsync();

        // ШАГ 7: Собираем финальный результат, добавляя реакции к каждому сообщению
        var result = messages.Select(m => new
        {
            m.Id,
            m.Text,
            m.Timestamp,
            m.SenderId,
            m.SenderName,
            m.RoomId,
            m.FileName,
            m.FileUrl,
            m.FileSize,
            m.IsFile,
            m.IsVoice,
            m.IsEdited,
            m.IsDeleted,
            m.Status,
            Reactions = reactionsByMessage.ContainsKey(m.Id)
                ? reactionsByMessage[m.Id]
                : new List<dynamic>()
        });

        return Ok(new { messages = result, hasMore });
    }
}