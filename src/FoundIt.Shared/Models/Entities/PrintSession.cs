using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class PrintSession
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Guid TagId { get; set; }
    public Guid ItemId { get; set; }
    public int StickerCount { get; set; }
    public PrintSessionState State { get; set; }
    public string WatermarkToken { get; set; } = string.Empty;
    public DateTime ReservedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    public Account Account { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
    public Item Item { get; set; } = null!;
}
