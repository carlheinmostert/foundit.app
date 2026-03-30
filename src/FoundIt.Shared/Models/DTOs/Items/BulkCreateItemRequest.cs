using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class BulkCreateItemRequest
{
    [Required]
    public List<CreateItemRequest> Items { get; init; } = [];
}
