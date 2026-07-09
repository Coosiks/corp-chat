namespace ChatServer.Models;

public enum MessageStatus
{
    Sent = 0,
    Delivered = 1,
    Read = 2
}

public class Message
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? SenderId { get; set; }
    public int RoomId { get; set; }

    public string? FileName { get; set; }
    public string? FileUrl { get; set; }
    public long? FileSize { get; set; }
    public bool IsFile { get; set; }
    public bool IsVoice { get; set; }

    public bool IsEdited { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? EditedAt { get; set; }

    public MessageStatus Status { get; set; } = MessageStatus.Sent;

    public ApplicationUser? Sender { get; set; }
    public Room? Room { get; set; }

    public ICollection<MessageReaction> Reactions { get; set; } = new List<MessageReaction>();
}