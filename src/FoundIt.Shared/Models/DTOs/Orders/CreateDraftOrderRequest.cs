using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Orders;

public sealed class CreateDraftOrderRequest
{
    [Required]
    public Guid ItemId { get; set; }

    [Required]
    [MinLength(1)]
    public List<PrintLineItem> Lines { get; set; } = [];
}

public sealed class PrintLineItem
{
    [Required]
    public Guid TagVariantId { get; set; }

    [Required]
    public Guid PrintTemplateId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;
}
