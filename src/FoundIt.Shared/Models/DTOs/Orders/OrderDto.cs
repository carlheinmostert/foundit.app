namespace FoundIt.Shared.Models.DTOs.Orders;

public sealed class OrderDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public List<OrderItemDto> Items { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? InvoicePdfUrl { get; set; }
    public DateTime? PaidAt { get; set; }
}

public sealed class OrderItemDto
{
    public Guid Id { get; set; }
    public Guid? ItemId { get; set; }
    public string? ItemDescription { get; set; }
    public Guid? TagId { get; set; }
    public Guid? TagVariantId { get; set; }
    public string? TagVariantName { get; set; }
    public Guid? PrintTemplateId { get; set; }
    public string? PrintTemplateName { get; set; }
    public int? PrintTemplateWidthMm { get; set; }
    public int? PrintTemplateHeightMm { get; set; }
    public Guid? ProductTemplateId { get; set; }
    public string? ProductName { get; set; }
    public string? ProductImageUrl { get; set; }
    public Guid? CreditBundleId { get; set; }
    public string? CreditBundleName { get; set; }
    public int? CreditBundleCredits { get; set; }
    public string Type { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}
