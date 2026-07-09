// Pages/Admin/AuditLogs.cshtml.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;

namespace ChatServer.Pages.Admin;

[Authorize(Roles = "Admin")]
public class AuditLogsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public AuditLogsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<AuditLog> Logs { get; set; } = new();

    public async Task OnGetAsync()
    {
        Logs = await _context.AuditLogs
            .OrderByDescending(l => l.Timestamp)
            .Take(100) // Показываем последние 100 записей
            .ToListAsync();
    }
}