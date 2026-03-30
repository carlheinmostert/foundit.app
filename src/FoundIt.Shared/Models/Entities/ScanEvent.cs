using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class ScanEvent
{
    public Guid Id { get; set; }
    public Guid TagId { get; set; }
    public ScanEventType Type { get; set; }
    public string? IpAddress { get; set; }
    public decimal? GeoLatitude { get; set; }
    public decimal? GeoLongitude { get; set; }
    public string? GeoCity { get; set; }
    public string? GeoCountry { get; set; }
    public string? LocationText { get; set; }
    public string? FinderName { get; set; }
    public string? FinderContact { get; set; }
    public string? FinderPhotoUrl { get; set; }
    public string? Message { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }

    public Tag Tag { get; set; } = null!;
}
