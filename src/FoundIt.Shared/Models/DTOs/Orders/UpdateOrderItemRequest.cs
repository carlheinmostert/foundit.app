using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Orders;

public sealed class UpdateOrderItemRequest
{
    [Range(1, 100)]
    public int? Quantity { get; set; }

    public Guid? ProductTemplateId { get; set; }

    public decimal? UnitPrice { get; set; }
}
