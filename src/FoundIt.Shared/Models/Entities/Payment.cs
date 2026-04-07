namespace FoundIt.Shared.Models.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string PayFastPaymentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal AmountGross { get; set; }
    public decimal AmountFee { get; set; }
    public decimal AmountNet { get; set; }
    public string? RawItnData { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Order Order { get; set; } = null!;
}
