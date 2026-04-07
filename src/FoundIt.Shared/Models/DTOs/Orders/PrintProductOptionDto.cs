namespace FoundIt.Shared.Models.DTOs.Orders;

public sealed class PrintProductOptionDto
{
    public Guid ProductTemplateId { get; set; }
    public Guid PrintProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public List<string> Categories { get; set; } = [];
}
