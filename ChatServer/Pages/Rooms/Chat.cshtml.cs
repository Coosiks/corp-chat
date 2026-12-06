// Pages/Rooms/Chat.cshtml.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;

namespace ChatServer.Pages.Rooms;

[Authorize]
public class ChatModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public ChatModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty(SupportsGet = true)]
    public int RoomId { get; set; }

    public Room? Room { get; set; }
    public IList<Message> Messages { get; set; } = new List<Message>();

    public async Task<IActionResult> OnGetAsync()
    {
        Room = await _context.Rooms
            .FirstOrDefaultAsync(r => r.Id == RoomId);

        if (Room == null)
            return RedirectToPage("Index");

        if (!string.IsNullOrEmpty(Room.Password) &&
            !User.IsInRole("Admin") &&
            HttpContext.Session.GetString($"RoomUnlocked_{Room.Id}") != "true")
        {
            TempData["Error"] = "Для входа в закрытую комнату введите пароль.";
            return RedirectToPage("Index");
        }


        Messages = await _context.Messages
            .Include(m => m.Sender)
            .Include(m => m.Reactions)
                .ThenInclude(r => r.User)
            .Where(m => m.RoomId == RoomId)
            .OrderByDescending(m => m.Timestamp)
            .Take(50)
            .OrderBy(m => m.Timestamp)
            .ToListAsync();

        return Page();
    }
}