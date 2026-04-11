namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class UpdateAccountRequest
{
    public string? DisplayName { get; init; }
    public string? PhoneNumber { get; init; }
    public string? ShippingAddress { get; init; }
    public string? WhatsAppNumber { get; init; }
    public bool? WhatsAppOptIn { get; init; }
}
