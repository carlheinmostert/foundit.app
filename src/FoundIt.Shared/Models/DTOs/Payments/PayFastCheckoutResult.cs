namespace FoundIt.Shared.Models.DTOs.Payments;

public sealed class PayFastCheckoutResult
{
    public string RedirectUrl { get; set; } = string.Empty;
    public Dictionary<string, string> FormFields { get; set; } = new();
    public Guid PaymentId { get; set; }
}
