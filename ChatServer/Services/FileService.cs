// ChatServer/Services/FileService.cs
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;

namespace ChatServer.Services;

public interface IFileService
{
    Task<(bool Success, Message? FileMessage, string? Error)> SaveFileAsync(
        IFormFile file, int roomId, string userId, bool isVoice = false);
    Task<Message?> GetFileMessageAsync(int messageId);
}

public class FileService : IFileService
{
    private readonly IWebHostEnvironment _env;
    private readonly ApplicationDbContext _context;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp",
        ".pdf", ".doc", ".docx", ".txt", ".rtf",
        ".xls", ".xlsx", ".ppt", ".pptx",
        ".zip", ".rar", ".7z", ".tar", ".gz",
        ".mp3", ".wav", ".ogg", ".webm", ".m4a", ".aac", ".flac",
        ".mp4", ".avi", ".mov", ".mkv"
    };

    private const long MaxFileSize = 10 * 1024 * 1024; // 10 МБ

    public FileService(IWebHostEnvironment env, ApplicationDbContext context)
    {
        _env = env;
        _context = context;
    }

    public async Task<(bool Success, Message? FileMessage, string? Error)> SaveFileAsync(
        IFormFile file, int roomId, string userId, bool isVoice = false)
    {
        if (file == null || file.Length == 0)
            return (false, null, "Файл не выбран или пуст");

        if (file.Length > MaxFileSize)
            return (false, null, $"Файл слишком большой (макс. {MaxFileSize / 1024 / 1024} МБ)");

        var fileName = !string.IsNullOrEmpty(file.FileName) ? file.FileName : "unknown";
        var ext = Path.GetExtension(fileName)?.ToLowerInvariant() ?? string.Empty;

        if (string.IsNullOrEmpty(ext) && isVoice)
        {
            ext = ".webm";
            fileName = $"voice_{Guid.NewGuid()}{ext}";
        }

        if (string.IsNullOrEmpty(ext))
        {
            ext = GetExtensionFromContentType(file.ContentType);
            if (!string.IsNullOrEmpty(ext))
                fileName = $"file_{Guid.NewGuid()}{ext}";
        }

        if (!string.IsNullOrEmpty(ext) && !AllowedExtensions.Contains(ext))
            return (false, null, $"Недопустимый тип файла (расширение: '{ext}')");

        var uniqueName = $"{Guid.NewGuid()}{ext}";
        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsFolder);
        var filePath = Path.Combine(uploadsFolder, uniqueName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        var message = new Message
        {
            Text = isVoice ? "🎤 Голосовое сообщение" : $"📎 Файл: {file.FileName ?? fileName}",
            Timestamp = DateTime.UtcNow,
            SenderId = userId,
            RoomId = roomId,
            FileName = file.FileName ?? fileName,
            FileUrl = $"/uploads/{uniqueName}",
            FileSize = file.Length,
            IsFile = !isVoice,
            IsVoice = isVoice,
            IsEdited = false,
            IsDeleted = false
        };

        _context.Messages.Add(message);
        await _context.SaveChangesAsync();

        return (true, message, null);
    }

    private static string? GetExtensionFromContentType(string? contentType)
    {
        return contentType?.ToLowerInvariant() switch
        {
            "audio/webm" => ".webm",
            "audio/mp3" or "audio/mpeg" => ".mp3",
            "audio/wav" or "audio/x-wav" => ".wav",
            "audio/ogg" => ".ogg",
            "audio/mp4" or "audio/aac" => ".m4a",
            "audio/flac" => ".flac",
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "application/pdf" => ".pdf",
            "application/zip" => ".zip",
            _ => null
        };
    }

    public async Task<Message?> GetFileMessageAsync(int messageId) =>
        await _context.Messages.FindAsync(messageId);
}