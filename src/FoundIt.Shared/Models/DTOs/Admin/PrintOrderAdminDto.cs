using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.DTOs.Admin;

/// <summary>Fulfillment view: one Order with all its print items grouped together.</summary>
public sealed class FulfillmentOrderDto
{
    public Guid OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = string.Empty;

    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? ShippingAddress { get; set; }

    public string? InvoiceNumber { get; set; }
    public string? InvoicePdfUrl { get; set; }
    public decimal? InvoiceTotal { get; set; }

    public List<FulfillmentPrintItemDto> PrintItems { get; set; } = [];
}

/// <summary>Individual print item within a fulfillment order.</summary>
public sealed class FulfillmentPrintItemDto
{
    public Guid PrintOrderId { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid TagId { get; set; }
    public string Format { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? TrackingNumber { get; set; }
    public int Quantity { get; set; }

    public string? ItemDescription { get; set; }
    public string? VariantName { get; set; }
    public string? TemplateName { get; set; }
}

public sealed class UpdatePrintOrderStatusRequest
{
    public PrintOrderStatus Status { get; set; }
    public string? TrackingNumber { get; set; }
}
