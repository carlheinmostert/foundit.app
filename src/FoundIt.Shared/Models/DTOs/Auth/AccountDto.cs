namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class AccountDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string? ShippingAddress { get; init; }
    public int PrintCreditsRemaining { get; init; }
    public DateTime CreatedAt { get; init; }
}
