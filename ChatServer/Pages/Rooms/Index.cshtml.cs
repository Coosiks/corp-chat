// Pages/Rooms/Index.cshtml.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;
using ChatServer.Services; // 👈 Пространство имён твоего AuditService
using System.Security.Claims;

namespace ChatServer.Pages.Rooms;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly AuditService _audit; // 👈 Внедряем сервис аудита

    public IndexModel(ApplicationDbContext context, AuditService audit)
    {
        _context = context;
        _audit = audit;
    }

    public IList<Room> Rooms { get; set; } = new List<Room>();

    [BindProperty] public string? RoomName { get; set; }
    [BindProperty] public string? RoomPassword { get; set; }
    public Room? RoomToEdit { get; set; }
    [BindProperty] public int? EditRoomId { get; set; }
    [BindProperty] public int JoinRoomId { get; set; }
    [BindProperty] public string? JoinPassword { get; set; }
    public string? ErrorMessage { get; set; }

    // Вспомогательные методы для получения данных текущего пользователя
    private string GetCurrentUserName() => User.Identity?.Name ?? "Неизвестный пользователь";
    private string GetCurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";

    public async Task OnGetAsync()
    {
        if (TempData["Error"] is string tempError && !string.IsNullOrWhiteSpace(tempError))
        {
            ErrorMessage = tempError;
        }

        Rooms = await _context.Rooms.Include(r => r.Messages).ToListAsync();

        // Если открыли страницу с параметром EditRoomId в URL
        if (Request.Query.ContainsKey("EditRoomId") && int.TryParse(Request.Query["EditRoomId"], out var id))
        {
            RoomToEdit = await _context.Rooms.FindAsync(id);
            if (RoomToEdit != null)
            {
                EditRoomId = RoomToEdit.Id;
                RoomName = RoomToEdit.Name;
            }
        }
    }

    // 👇 Создание новой комнаты (Только Админ)
    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!User.IsInRole("Admin")) return RedirectToPage();
        if (string.IsNullOrWhiteSpace(RoomName)) return RedirectToPage();

        var room = new Room
        {
            Name = RoomName.Trim(),
            Password = !string.IsNullOrWhiteSpace(RoomPassword) ? RoomPassword : null
        };

        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // 📜 Запись в журнал аудита
        await _audit.LogAsync(GetCurrentUserId(), "CreateRoom", $"Создал комнату: {room.Name} (ID: {room.Id})");

        return RedirectToPage();
    }

    // 👇 Редактирование комнаты (Только Админ)
    public async Task<IActionResult> OnPostEditAsync()
    {
        if (!User.IsInRole("Admin") || !EditRoomId.HasValue) return RedirectToPage();

        var room = await _context.Rooms.FindAsync(EditRoomId.Value);
        if (room == null) return NotFound();

        var oldName = room.Name;
        room.Name = RoomName?.Trim() ?? room.Name;
        var details = $"Изменил комнату '{oldName}' → '{room.Name}' (ID: {room.Id})";

        // Если ввели новый пароль — обновляем и логируем
        if (!string.IsNullOrWhiteSpace(RoomPassword))
        {
            room.Password = RoomPassword;
            details += ", обновлён пароль";
        }

        await _context.SaveChangesAsync();

        // 📜 Запись в журнал аудита
        await _audit.LogAsync(GetCurrentUserId(), "EditRoom", details);

        return RedirectToPage(); // Выход из режима редактирования
    }

    public IActionResult OnGetCancelEdit() => RedirectToPage();

    // 👇 Вход в комнату (Проверка пароля)
    public async Task<IActionResult> OnPostJoinAsync()
    {
        var room = await _context.Rooms.FindAsync(JoinRoomId);
        if (room == null) return NotFound();

        if (!string.IsNullOrEmpty(room.Password) && room.Password != JoinPassword)
        {
            ErrorMessage = "Неверный пароль для этой комнаты.";
            Rooms = await _context.Rooms.Include(r => r.Messages).ToListAsync();
            return Page();
        }

        if (!string.IsNullOrEmpty(room.Password))
        {
            HttpContext.Session.SetString($"RoomUnlocked_{room.Id}", "true");
        }

        return RedirectToPage("Chat", new { roomId = room.Id });
    }

    // 👇 Удаление комнаты (Только Админ)
    public async Task<IActionResult> OnPostDeleteAsync(int roomId)
    {
        if (!User.IsInRole("Admin")) return RedirectToPage();

        var room = await _context.Rooms.FindAsync(roomId);
        if (room != null)
        {
            // 📜 Запись в журнал аудита ПЕРЕД удалением
            await _audit.LogAsync(GetCurrentUserId(), "DeleteRoom", $"Удалил комнату: {room.Name} (ID: {room.Id})");

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
        }

        return RedirectToPage();
    }
}