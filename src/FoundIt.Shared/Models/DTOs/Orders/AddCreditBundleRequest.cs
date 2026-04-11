namespace FoundIt.Shared.Models.DTOs.Orders;

public sealed class AddCreditBundleRequest
{
    public Guid CreditBundleId { get; set; }
    public int Quantity { get; set; } = 1;
}
