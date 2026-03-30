namespace FoundIt.Shared.Models.DTOs.ScanEvents;

public sealed class ScanEventDto
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string? IpAddress { get; init; }
    public string? GeoCity { get; init; }
    public string? GeoCountry { get; init; }
    public decimal? GeoLatitude { get; init; }
    public decimal? GeoLongitude { get; init; }
    public string? LocationText { get; init; }
    public string? FinderName { get; init; }
    public string? FinderContact { get; init; }
    public string? FinderPhotoUrl { get; init; }
    public string? Message { get; init; }
    public bool IsRead { get; init; }
    public DateTime CreatedAt { get; init; }
}
