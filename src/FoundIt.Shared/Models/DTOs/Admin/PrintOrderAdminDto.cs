using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class PrintOrderAdminDto
{
    public Guid Id { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid TagId { get; set; }
    public string Format { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? TrackingNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Denormalized for display
    public string? OwnerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? ItemName { get; set; }
    public string? ShippingAddress { get; set; }
    public int Quantity { get; set; }
    public string? VariantName { get; set; }
    public string? TemplateName { get; set; }
}

public sealed class UpdatePrintOrderStatusRequest
{
    public PrintOrderStatus Status { get; set; }
    public string? TrackingNumber { get; set; }
}
