// Controllers/FilesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ChatServer.Services;
using ChatServer.Hubs;
using ChatServer.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatServer.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly ILogger<FilesController> _logger;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly ApplicationDbContext _context;

    public FilesController(
        IFileService fileService, 
        ILogger<FilesController> logger,
        IHubContext<ChatHub> hubContext,
        ApplicationDbContext context)
    {
        _fileService = fileService;
        _logger = logger;
        _hubContext = hubContext;
        _context = context;
    }

    /// <summary>
    /// Загрузка файла или голосового сообщения в чат
    /// </summary>
    [HttpPost("upload")]
    [RequestSizeLimit(15 * 1024 * 1024)] // 15 МБ максимум
    public async Task<IActionResult> UploadFile(
        IFormFile file,
        [FromForm] int roomId,
        [FromForm] bool isVoice = false)
    {
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning("Попытка загрузить пустой файл");
            return BadRequest("Файл не выбран или пуст");
        }

        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            _logger.LogWarning("Попытка загрузки файла неавторизованным пользователем");
            return Unauthorized();
        }

        try
        {
            var (success, fileMessage, error) = await _fileService.SaveFileAsync(file, roomId, userId, isVoice);

            if (!success || fileMessage == null)
            {
                _logger.LogWarning("Ошибка загрузки файла: {Error}", error);
                return BadRequest(error ?? "Неизвестная ошибка при загрузке файла");
            }

            // Получаем имя отправителя
            var sender = await _context.Users.FindAsync(userId);
            var senderName = sender?.FullName ?? sender?.UserName ?? "Unknown";

            // ОТПРАВЛЯЕМ УВЕДОМЛЕНИЕ ЧЕРЕЗ SIGNALR ВСЕМ КЛИЕНТАМ В КОМНАТЕ
            await _hubContext.Clients.Group(roomId.ToString()).SendAsync(
                "ReceiveMessage",
                senderName,
                fileMessage.Text,
                fileMessage.Timestamp,
                fileMessage.FileUrl,
                fileMessage.FileName,
                fileMessage.IsFile,
                fileMessage.IsVoice,
                fileMessage.Id,
                fileMessage.SenderId,
                (int)fileMessage.Status
            );

            _logger.LogInformation("Файл {FileName} успешно загружен в комнату {RoomId} и отправлен клиентам",
                fileMessage.FileName, roomId);

            return Ok(new
            {
                fileMessage.Id,
                fileMessage.Text,
                fileMessage.Timestamp,
                fileMessage.SenderId,
                fileMessage.RoomId,
                fileMessage.FileName,
                fileMessage.FileUrl,
                fileMessage.FileSize,
                fileMessage.IsFile,
                fileMessage.IsVoice,
                fileMessage.Status
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Исключение при загрузке файла");
            return StatusCode(500, "Внутренняя ошибка сервера при загрузке файла");
        }
    }
}