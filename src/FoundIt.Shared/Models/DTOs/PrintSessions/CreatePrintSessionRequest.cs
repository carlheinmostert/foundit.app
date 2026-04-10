namespace FoundIt.Shared.Models.DTOs.PrintSessions;

public sealed class CreatePrintSessionRequest
{
    public Guid ItemId { get; init; }
    public int StickerCount { get; init; }
}
