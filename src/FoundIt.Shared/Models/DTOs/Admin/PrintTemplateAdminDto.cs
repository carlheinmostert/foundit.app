using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class PrintTemplateAdminDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int WidthMm { get; set; }
    public int HeightMm { get; set; }
    public string Shape { get; set; } = string.Empty;
    public bool ShowBrandText { get; set; }
    public bool ShowTagline { get; set; }
    public bool AllowName { get; set; }
    public int BleedMm { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class SavePrintTemplateRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public int WidthMm { get; set; }
    public int HeightMm { get; set; }
    [MaxLength(20)]
    public string Shape { get; set; } = "Square";
    public bool ShowBrandText { get; set; }
    public bool ShowTagline { get; set; }
    public bool AllowName { get; set; }
    public int BleedMm { get; set; } = 2;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}
