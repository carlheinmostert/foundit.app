using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Tags;

public sealed class ClaimPrePrintTagRequest
{
    [Required]
    public Guid ItemId { get; set; }
}
