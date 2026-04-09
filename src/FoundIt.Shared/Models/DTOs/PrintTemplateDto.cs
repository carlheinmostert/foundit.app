namespace FoundIt.Shared.Models.DTOs;

public sealed class PrintTemplateDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int WidthMm { get; set; }
    public int HeightMm { get; set; }
    public string Shape { get; set; } = string.Empty;
    public int BleedMm { get; set; }
    public int SortOrder { get; set; }
}
