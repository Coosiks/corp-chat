// Models/Room.cs
using System.ComponentModel.DataAnnotations;

namespace ChatServer.Models;

public class Room
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // 👇 Добавляем поле для пароля (nullable, чтобы комната могла быть открытой)
    public string? Password { get; set; }

    public ICollection<Message> Messages { get; set; } = new List<Message>();
}