using AngularApp_freetrial.Server.Common.Domain;

namespace AngularApp_freetrial.Server.Modules.Catalog.Domain;

public sealed class Product : AuditableEntity
{
    private Product() { }

    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;
    public string Sku { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int StockQuantity { get; private set; }
    public bool IsActive { get; private set; }

    public static Product Create(Guid categoryId, string name, string sku, decimal price, int stockQuantity)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("CategoryId is required.", nameof(categoryId));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        if (price <= 0)
            throw new ArgumentOutOfRangeException(nameof(price), "Price must be greater than zero.");
        if (stockQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(stockQuantity), "Stock cannot be negative.");

        return new Product
        {
            Id = Guid.CreateVersion7(),
            CategoryId = categoryId,
            Name = name.Trim(),
            Sku = sku.Trim().ToUpperInvariant(),
            Price = price,
            StockQuantity = stockQuantity,
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(newPrice), "Price must be greater than zero.");

        Price = newPrice;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void AdjustStock(int delta)
    {
        var updated = StockQuantity + delta;
        if (updated < 0)
            throw new InvalidOperationException("Insufficient stock.");

        StockQuantity = updated;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
