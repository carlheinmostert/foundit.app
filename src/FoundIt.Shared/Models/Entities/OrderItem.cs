using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid? ItemId { get; set; }
    public Guid? TagId { get; set; }
    public Guid? TagVariantId { get; set; }
    public Guid? PrintTemplateId { get; set; }
    public Guid? ProductTemplateId { get; set; }
    public Guid? CreditBundleId { get; set; }
    public OrderItemType Type { get; set; }
    public string? PrintFormat { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime CreatedAt { get; set; }

    public Order Order { get; set; } = null!;
    public Item? Item { get; set; }
    public Tag? Tag { get; set; }
    public CreditBundle? CreditBundle { get; set; }
    public PrintOrder? PrintOrder { get; set; }
    public TagOrder? TagOrder { get; set; }
}
