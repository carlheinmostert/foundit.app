namespace FoundIt.Shared.Models.DTOs.PrintSessions;

public sealed class PrintSessionDto
{
    public Guid Id { get; init; }
    public Guid ItemId { get; init; }
    public Guid TagId { get; init; }
    public int StickerCount { get; init; }
    public string State { get; init; } = string.Empty;
    public string WatermarkToken { get; init; } = string.Empty;
    public int BalanceAfter { get; init; }
    public DateTime ReservedAt { get; init; }
}
