using System.Text.Json;
using FoundIt.Shared.Models.Enums;
using Microsoft.AspNetCore.Identity;

namespace FoundIt.Shared.Models.Entities;

public class Account : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public AccountStatus Status { get; set; }
    public DateTime TermsAcceptedAt { get; set; }
    public DateTime PrivacyAcceptedAt { get; set; }
    public JsonDocument? NotificationPrefs { get; set; }
    public string? ShippingAddress { get; set; }
    public int PrintCreditsRemaining { get; set; } = 5;
    public bool HasUsedTrialTag { get; set; }
    public string? WhatsAppNumber { get; set; }
    public bool WhatsAppVerified { get; set; }
    public DateTime? WhatsAppVerifiedAt { get; set; }
    public string? WhatsAppVerifyCode { get; set; }
    public DateTime? WhatsAppVerifyCodeExpiresAt { get; set; }
    public bool WhatsAppOptIn { get; set; }
    public DateTime? WhatsAppOptInAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public List<AuthProvider> AuthProviders { get; set; } = [];
    public List<FamilyMember> FamilyMembers { get; set; } = [];
    public List<Item> Items { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public List<Order> Orders { get; set; } = [];
    public List<Tag> Tags { get; set; } = [];
    public List<Notification> Notifications { get; set; } = [];
}
