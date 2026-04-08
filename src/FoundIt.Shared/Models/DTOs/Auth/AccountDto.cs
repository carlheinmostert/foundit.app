namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class AccountDto
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int FreeCreditsRemaining { get; init; }
    public string? WhatsAppNumber { get; init; }
    public bool WhatsAppVerified { get; init; }
    public DateTime? WhatsAppVerifiedAt { get; init; }
    public bool WhatsAppOptIn { get; init; }
    public DateTime? WhatsAppOptInAt { get; init; }
    public List<string> Roles { get; init; } = [];
    public DateTime CreatedAt { get; init; }
}
