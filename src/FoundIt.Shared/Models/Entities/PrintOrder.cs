using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class PrintOrder
{
    public Guid Id { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid TagId { get; set; }
    public string Format { get; set; } = string.Empty;
    public PrintOrderStatus Status { get; set; }
    public string? TrackingNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public OrderItem OrderItem { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}
