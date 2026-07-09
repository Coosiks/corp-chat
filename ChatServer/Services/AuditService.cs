using Microsoft.EntityFrameworkCore;
using ChatServer.Data;
using ChatServer.Models;

namespace ChatServer.Services;

public class AuditService
{
    private readonly ApplicationDbContext _context;

    public AuditService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(string userId, string action, string details)
    {
        var log = new AuditLog
        {
            UserId = userId,
            Action = action,
            Details = details
        };
        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}