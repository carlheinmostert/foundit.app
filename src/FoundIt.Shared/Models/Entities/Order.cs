using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class Order
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public bool IsInCart { get; set; }
    public string? PaymentReference { get; set; }
    public Guid? PaymentId { get; set; }
    public string? ShippingAddress { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public List<OrderItem> OrderItems { get; set; } = [];
    public Invoice? Invoice { get; set; }
}
