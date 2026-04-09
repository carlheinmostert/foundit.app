namespace FoundIt.Shared.Models.Entities;

public class PrintTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int WidthMm { get; set; }
    public int HeightMm { get; set; }
    public string Shape { get; set; } = "Square"; // Square | Rectangle
    public int BleedMm { get; set; } = 2;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<ProductTemplate> ProductTemplates { get; set; } = [];
}
