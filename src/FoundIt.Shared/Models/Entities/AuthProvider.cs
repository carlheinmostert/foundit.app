namespace FoundIt.Shared.Models.Entities;

public class AuthProvider
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderAccountId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Account Account { get; set; } = null!;
}
