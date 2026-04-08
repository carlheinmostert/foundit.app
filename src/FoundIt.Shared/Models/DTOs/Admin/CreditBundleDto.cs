using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class CreditBundleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveCreditBundleRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    [Range(1, 100)]
    public int Credits { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
