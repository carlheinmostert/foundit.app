using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

[Obsolete("Replaced by Tag.ActivatedAt")]
public class TagOrder
{
    public Guid Id { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid TagId { get; set; }
    public TagOrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public OrderItem OrderItem { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}
