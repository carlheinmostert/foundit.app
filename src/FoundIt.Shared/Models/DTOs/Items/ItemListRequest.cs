namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class ItemListRequest
{
    public string? Status { get; init; }
    public Guid? FamilyMemberId { get; init; }
    public Guid? CategoryId { get; init; }
    public string? Cursor { get; init; }
    public int Limit { get; init; } = 20;
}
