using FoundIt.Shared.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Data;

public static class SeedData
{
    public static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        string[] roles = ["Admin", "User"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid> { Name = role });
        }
    }

    public static async Task BootstrapAdminAsync(
        UserManager<Account> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        var adminEmail = configuration["AdminBootstrap:Email"]
            ?? Environment.GetEnvironmentVariable("FOUNDIT_ADMIN_EMAIL");

        if (string.IsNullOrEmpty(adminEmail))
            return;

        var user = await userManager.FindByEmailAsync(adminEmail);
        if (user is null)
        {
            logger.LogWarning("Admin bootstrap: user {Email} not found. Register first, then restart.", adminEmail);
            return;
        }

        if (!await userManager.IsInRoleAsync(user, "Admin"))
        {
            await userManager.AddToRoleAsync(user, "Admin");
            logger.LogInformation("Admin bootstrap: promoted {Email} to Admin role.", adminEmail);
        }

        if (!await userManager.IsInRoleAsync(user, "User"))
            await userManager.AddToRoleAsync(user, "User");
    }

    public static async Task SeedCatalogueDataAsync(AppDbContext db)
    {
        if (await EntityFrameworkQueryableExtensions.AnyAsync(db.CreditBundles))
            return; // Already seeded

        var now = DateTime.UtcNow;

        // -----------------------------------------------------------------
        // Categories — system-managed (AccountId = null), two-level hierarchy
        // -----------------------------------------------------------------
        var clothing = NewCategory("Clothing", null, now);
        var bags = NewCategory("Bags", null, now);
        var electronics = NewCategory("Electronics", null, now);
        var schoolSupplies = NewCategory("School Supplies", null, now);
        var sportsEquipment = NewCategory("Sports Equipment", null, now);
        var drinkware = NewCategory("Drinkware", null, now);
        var lunchware = NewCategory("Lunchware", null, now);
        var accessories = NewCategory("Accessories", null, now);
        var musicalInstruments = NewCategory("Musical Instruments", null, now);
        var myStuff = NewCategory("My Stuff", null, now);

        var l1Categories = new[]
        {
            clothing, bags, electronics, schoolSupplies, sportsEquipment,
            drinkware, lunchware, accessories, musicalInstruments, myStuff
        };

        // L2 under Clothing
        var clothingChildren = new[]
        {
            NewCategory("School Uniform", clothing.Id, now),
            NewCategory("Casual Wear", clothing.Id, now),
            NewCategory("Sportswear", clothing.Id, now),
            NewCategory("Outerwear", clothing.Id, now),
            NewCategory("Swimwear", clothing.Id, now),
        };

        // L2 under Bags
        var bagsChildren = new[]
        {
            NewCategory("Backpack", bags.Id, now),
            NewCategory("Lunch Bag", bags.Id, now),
            NewCategory("Sports Bag", bags.Id, now),
            NewCategory("Travel Bag", bags.Id, now),
        };

        // L2 under Electronics
        var electronicsChildren = new[]
        {
            NewCategory("Laptop", electronics.Id, now),
            NewCategory("Tablet", electronics.Id, now),
            NewCategory("Phone", electronics.Id, now),
            NewCategory("Headphones", electronics.Id, now),
            NewCategory("Smartwatch", electronics.Id, now),
        };

        // L2 under School Supplies
        var schoolSuppliesChildren = new[]
        {
            NewCategory("Pencil Case", schoolSupplies.Id, now),
            NewCategory("Calculator", schoolSupplies.Id, now),
            NewCategory("Stationery Set", schoolSupplies.Id, now),
        };

        // L2 under Sports Equipment
        var sportsChildren = new[]
        {
            NewCategory("Cricket Bat", sportsEquipment.Id, now),
            NewCategory("Soccer Boots", sportsEquipment.Id, now),
            NewCategory("Tennis Racket", sportsEquipment.Id, now),
            NewCategory("Hockey Stick", sportsEquipment.Id, now),
            NewCategory("Skateboard", sportsEquipment.Id, now),
        };

        // L2 under Drinkware
        var drinkwareChildren = new[]
        {
            NewCategory("Water Bottle", drinkware.Id, now),
            NewCategory("Flask", drinkware.Id, now),
            NewCategory("Sippy Cup", drinkware.Id, now),
        };

        // L2 under Lunchware
        var lunchwareChildren = new[]
        {
            NewCategory("Lunch Box", lunchware.Id, now),
            NewCategory("Food Container", lunchware.Id, now),
        };

        // L2 under Accessories
        var accessoriesChildren = new[]
        {
            NewCategory("Watch", accessories.Id, now),
            NewCategory("Sunglasses", accessories.Id, now),
            NewCategory("Jewellery", accessories.Id, now),
            NewCategory("Keys", accessories.Id, now),
            NewCategory("Wallet", accessories.Id, now),
        };

        // L2 under Musical Instruments
        var musicalChildren = new[]
        {
            NewCategory("Guitar", musicalInstruments.Id, now),
            NewCategory("Violin", musicalInstruments.Id, now),
            NewCategory("Recorder", musicalInstruments.Id, now),
            NewCategory("Keyboard", musicalInstruments.Id, now),
        };

        var allCategories = l1Categories
            .Concat(clothingChildren)
            .Concat(bagsChildren)
            .Concat(electronicsChildren)
            .Concat(schoolSuppliesChildren)
            .Concat(sportsChildren)
            .Concat(drinkwareChildren)
            .Concat(lunchwareChildren)
            .Concat(accessoriesChildren)
            .Concat(musicalChildren)
            .ToArray();

        db.Categories.AddRange(allCategories);

        // -----------------------------------------------------------------
        // Print Products
        // -----------------------------------------------------------------
        var vinylSticker = new PrintProduct
        {
            Id = Guid.NewGuid(),
            Name = "Vinyl Sticker",
            Description = "Durable waterproof vinyl sticker. Perfect for water bottles, laptops, and smooth surfaces.",
            IsActive = true,
            SortOrder = 1,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var ironOnTransfer = new PrintProduct
        {
            Id = Guid.NewGuid(),
            Name = "Iron-On Transfer",
            Description = "Heat-applied transfer for clothing. Survives machine washing.",
            IsActive = true,
            SortOrder = 2,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var sewnInLabel = new PrintProduct
        {
            Id = Guid.NewGuid(),
            Name = "Sewn-In Woven Label",
            Description = "Professional woven label. Ideal for school uniforms and clothing.",
            IsActive = true,
            SortOrder = 3,
            CreatedAt = now,
            UpdatedAt = now,
        };

        var clipOnTag = new PrintProduct
        {
            Id = Guid.NewGuid(),
            Name = "Clip-On Tag",
            Description = "Durable clip-on tag. Attaches to bags, backpacks, and zippers.",
            IsActive = true,
            SortOrder = 4,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.PrintProducts.AddRange(vinylSticker, ironOnTransfer, sewnInLabel, clipOnTag);

        // -----------------------------------------------------------------
        // Print Templates (sizes)
        // -----------------------------------------------------------------
        var smallSquare = NewTemplate("Small Square", 20, 20, "Square", false, false, false, 1, now);
        var mediumSquare = NewTemplate("Medium Square", 40, 40, "Square", true, false, false, 2, now);
        var largeSquare = NewTemplate("Large Square", 60, 60, "Square", true, true, true, 3, now);
        var xlSquare = NewTemplate("XL Square", 100, 100, "Square", true, true, true, 4, now);
        var smallRect = NewTemplate("Small Rectangle", 40, 20, "Rectangle", true, false, false, 5, now);
        var medRect = NewTemplate("Medium Rectangle", 60, 30, "Rectangle", true, true, false, 6, now);
        var largeRect = NewTemplate("Large Rectangle", 80, 40, "Rectangle", true, true, true, 7, now);

        db.PrintTemplates.AddRange(smallSquare, mediumSquare, largeSquare, xlSquare, smallRect, medRect, largeRect);

        // -----------------------------------------------------------------
        // Product Templates (pricing: PrintProduct x PrintTemplate)
        // -----------------------------------------------------------------
        var productTemplates = new List<ProductTemplate>
        {
            // Vinyl Sticker — all sizes
            NewProductTemplate(vinylSticker.Id, smallSquare.Id, 15m, now),
            NewProductTemplate(vinylSticker.Id, mediumSquare.Id, 25m, now),
            NewProductTemplate(vinylSticker.Id, largeSquare.Id, 35m, now),
            NewProductTemplate(vinylSticker.Id, xlSquare.Id, 55m, now),
            NewProductTemplate(vinylSticker.Id, smallRect.Id, 20m, now),
            NewProductTemplate(vinylSticker.Id, medRect.Id, 30m, now),
            NewProductTemplate(vinylSticker.Id, largeRect.Id, 45m, now),

            // Iron-On Transfer — Medium, Large, XL
            NewProductTemplate(ironOnTransfer.Id, mediumSquare.Id, 30m, now),
            NewProductTemplate(ironOnTransfer.Id, largeSquare.Id, 45m, now),
            NewProductTemplate(ironOnTransfer.Id, xlSquare.Id, 65m, now),

            // Sewn-In Woven Label — rectangles only
            NewProductTemplate(sewnInLabel.Id, smallRect.Id, 25m, now),
            NewProductTemplate(sewnInLabel.Id, medRect.Id, 35m, now),
            NewProductTemplate(sewnInLabel.Id, largeRect.Id, 50m, now),

            // Clip-On Tag — Medium, Large
            NewProductTemplate(clipOnTag.Id, mediumSquare.Id, 20m, now),
            NewProductTemplate(clipOnTag.Id, largeSquare.Id, 30m, now),
        };

        db.ProductTemplates.AddRange(productTemplates);

        // -----------------------------------------------------------------
        // Product Categories (which products work with which categories)
        // -----------------------------------------------------------------
        var productCategories = new List<ProductCategory>();

        // Vinyl Sticker — universal (all L1 categories)
        foreach (var cat in allCategories)
        {
            productCategories.Add(new ProductCategory
            {
                CategoryId = cat.Id,
                PrintProductId = vinylSticker.Id,
            });
        }

        // Iron-On Transfer — Clothing and children
        var clothingAll = new[] { clothing }.Concat(clothingChildren);
        foreach (var cat in clothingAll)
        {
            productCategories.Add(new ProductCategory
            {
                CategoryId = cat.Id,
                PrintProductId = ironOnTransfer.Id,
            });
        }

        // Sewn-In Woven Label — Clothing and children
        foreach (var cat in clothingAll)
        {
            productCategories.Add(new ProductCategory
            {
                CategoryId = cat.Id,
                PrintProductId = sewnInLabel.Id,
            });
        }

        // Clip-On Tag — Bags and Accessories (and children)
        var clipOnCategories = new[] { bags }.Concat(bagsChildren)
            .Concat(new[] { accessories }).Concat(accessoriesChildren);
        foreach (var cat in clipOnCategories)
        {
            productCategories.Add(new ProductCategory
            {
                CategoryId = cat.Id,
                PrintProductId = clipOnTag.Id,
            });
        }

        db.ProductCategories.AddRange(productCategories);

        // -----------------------------------------------------------------
        // Credit Bundles
        // -----------------------------------------------------------------
        db.CreditBundles.AddRange(
            new CreditBundle
            {
                Id = Guid.NewGuid(), Name = "Starter Pack", Credits = 5,
                Price = 49m, Currency = "ZAR", IsActive = true, SortOrder = 1, CreatedAt = now,
            },
            new CreditBundle
            {
                Id = Guid.NewGuid(), Name = "Family Pack", Credits = 10,
                Price = 89m, Currency = "ZAR", IsActive = true, SortOrder = 2, CreatedAt = now,
            },
            new CreditBundle
            {
                Id = Guid.NewGuid(), Name = "School Pack", Credits = 20,
                Price = 149m, Currency = "ZAR", IsActive = true, SortOrder = 3, CreatedAt = now,
            },
            new CreditBundle
            {
                Id = Guid.NewGuid(), Name = "Bulk Pack", Credits = 50,
                Price = 299m, Currency = "ZAR", IsActive = true, SortOrder = 4, CreatedAt = now,
            }
        );

        await db.SaveChangesAsync();
    }

    private static Category NewCategory(string name, Guid? parentId, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        AccountId = null,
        ParentId = parentId,
        Name = name,
        CreatedAt = now,
    };

    private static PrintTemplate NewTemplate(
        string name, int widthMm, int heightMm, string shape,
        bool showBrand, bool showTagline, bool allowName,
        int sortOrder, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        WidthMm = widthMm,
        HeightMm = heightMm,
        Shape = shape,
        ShowBrandText = showBrand,
        ShowTagline = showTagline,
        AllowName = allowName,
        BleedMm = 2,
        IsActive = true,
        SortOrder = sortOrder,
        CreatedAt = now,
    };

    private static ProductTemplate NewProductTemplate(
        Guid productId, Guid templateId, decimal price, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        PrintProductId = productId,
        PrintTemplateId = templateId,
        Price = price,
        Currency = "ZAR",
        IsActive = true,
        CreatedAt = now,
    };
}
