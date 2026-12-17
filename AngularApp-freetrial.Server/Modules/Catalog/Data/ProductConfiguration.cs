using AngularApp_freetrial.Server.Modules.Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AngularApp_freetrial.Server.Modules.Catalog.Data;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", "catalog", table =>
        {
            table.HasCheckConstraint("ck_products_price_positive", "\"Price\" > 0");
            table.HasCheckConstraint("ck_products_stock_non_negative", "\"StockQuantity\" >= 0");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Sku)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.Price)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.StockQuantity).IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc);

        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Sku)
            .IsUnique()
            .HasDatabaseName("ux_products_sku");

        builder.HasIndex(x => new { x.CategoryId, x.IsActive })
            .HasDatabaseName("ix_products_category_active");
    }
}
