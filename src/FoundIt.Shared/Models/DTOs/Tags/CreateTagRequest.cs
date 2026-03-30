using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Tags;

public sealed class CreateTagRequest
{
    [Required]
    public Guid ItemId { get; init; }
}
