using AngularApp_freetrial.Server.Common.Caching;
using AngularApp_freetrial.Server.Modules.Catalog.Caching;
using AngularApp_freetrial.Server.Modules.Catalog.Domain;
using AngularApp_freetrial.Server.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AngularApp_freetrial.Server.Data;

public static class CatalogSeeder
{
    public static async Task SeedDevelopmentDataAsync(
        AppDbContext db,
        IPasswordHasher<AppUser> hasher,
        ICacheService? cache = null,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Users.AnyAsync(u => u.Role == "Admin", cancellationToken))
        {
            var admin = AppUser.Create("admin@local.dev", "System Admin", hasher.HashPassword(null!, "Admin123!"), "Admin");
            db.Users.Add(admin);
        }

        var existingCategories = await db.Categories.ToDictionaryAsync(c => c.Slug, cancellationToken);
        var addedCatalogData = false;

        Category EnsureCategory(string name, string slug)
        {
            if (existingCategories.TryGetValue(slug, out var found))
            {
                return found;
            }

            var created = Category.Create(name, slug);
            db.Categories.Add(created);
            existingCategories[slug] = created;
            addedCatalogData = true;
            return created;
        }

        var audio = EnsureCategory("Audio", "audio");
        var keyboards = EnsureCategory("Keyboards", "keyboards");
        var displays = EnsureCategory("Displays", "displays");
        var accessories = EnsureCategory("Accessories", "accessories");

        var existingSkus = (await db.Products.Select(p => p.Sku).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        void EnsureProduct(Category category, string name, string sku, decimal price, int stock)
        {
            if (existingSkus.Contains(sku))
            {
                return;
            }

            db.Products.Add(Product.Create(category.Id, name, sku, price, stock));
            existingSkus.Add(sku);
            addedCatalogData = true;
        }

        EnsureProduct(audio, "NovaPods Pro ANC", "NV-ANC-01", 249.00m, 14);
        EnsureProduct(keyboards, "Keychron Q1 Pro Wireless", "NV-KB-002", 199.00m, 22);
        EnsureProduct(displays, "Studio Display 4K OLED", "NV-DP-004", 699.00m, 5);
        EnsureProduct(accessories, "AeroGlide Carbon Mouse", "NV-MS-009", 89.00m, 0);

        await db.SaveChangesAsync(cancellationToken);

        if (addedCatalogData && cache is not null)
        {
            await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);
        }
    }
}
