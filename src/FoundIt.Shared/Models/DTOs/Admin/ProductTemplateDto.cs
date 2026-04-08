using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class ProductTemplateDto
{
    public Guid Id { get; set; }
    public Guid PrintProductId { get; set; }
    public string PrintProductName { get; set; } = string.Empty;
    public Guid PrintTemplateId { get; set; }
    public string PrintTemplateName { get; set; } = string.Empty;
    public int WidthMm { get; set; }
    public int HeightMm { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveProductTemplateRequest
{
    [Required]
    public Guid PrintProductId { get; set; }
    [Required]
    public Guid PrintTemplateId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public bool IsActive { get; set; } = true;
}
