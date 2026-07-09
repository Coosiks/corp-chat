// Models/AuditLog.cs
namespace ChatServer.Models;

public class AuditLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Кто выполнил действие
    public string UserId { get; set; } = string.Empty;

    // Тип действия: CreateRoom, DeleteUser, EditProfile и т.д.
    public string Action { get; set; } = string.Empty;

    // Описание: "Создал комнату: Общий чат", "Удалил пользователя: ivanov@company.local"
    public string Details { get; set; } = string.Empty;
}