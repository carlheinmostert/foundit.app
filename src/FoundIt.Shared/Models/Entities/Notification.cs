using System.Text.Json;
using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class Notification
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public JsonDocument? Data { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public Account Account { get; set; } = null!;
}
