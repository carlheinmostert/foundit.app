using System.Reflection;
using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Account, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<AuthProvider> AuthProviders => Set<AuthProvider>();
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<ItemPhoto> ItemPhotos => Set<ItemPhoto>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ScanEvent> ScanEvents => Set<ScanEvent>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<PrintOrder> PrintOrders => Set<PrintOrder>();
    public DbSet<TagOrder> TagOrders => Set<TagOrder>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PriceCatalogue> PriceCatalogue => Set<PriceCatalogue>();
    public DbSet<PrintProduct> PrintProducts => Set<PrintProduct>();
    public DbSet<PrintTemplate> PrintTemplates => Set<PrintTemplate>();
    public DbSet<ProductTemplate> ProductTemplates => Set<ProductTemplate>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<CreditBundle> CreditBundles => Set<CreditBundle>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<TagVariant> TagVariants => Set<TagVariant>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<PrePrintBatch> PrePrintBatches => Set<PrePrintBatch>();
    public DbSet<PrintSession> PrintSessions => Set<PrintSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        // Explicit property mapping — .NET 10 preview workaround
        modelBuilder.Entity<Item>(b =>
        {
            b.Property(i => i.ShowNameOnTag).HasDefaultValue(true);
            b.Property(i => i.ShowNameOnFinder).HasDefaultValue(true);
        });
    }
}
