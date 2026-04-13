namespace FoundIt.Shared.Models.DTOs.Tags;

public sealed class TagDto
{
    public Guid Id { get; init; }
    public string OpaqueId { get; init; } = string.Empty;
    public Guid ItemId { get; init; }
    public string ItemDescription { get; init; } = string.Empty;
    public Guid AccountId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? QrCodeUrl { get; init; }
    public bool IsTrialTag { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? TransferredAt { get; init; }
    public DateTime CreatedAt { get; init; }
}
