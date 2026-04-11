namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class AccountDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string? ShippingAddress { get; init; }
    public int PrintCreditsRemaining { get; set; }
    public string? WhatsAppNumber { get; init; }
    public bool WhatsAppVerified { get; init; }
    public DateTime? WhatsAppVerifiedAt { get; init; }
    public bool WhatsAppOptIn { get; init; }
    public DateTime? WhatsAppOptInAt { get; init; }
    public DateTime CreatedAt { get; init; }
}
