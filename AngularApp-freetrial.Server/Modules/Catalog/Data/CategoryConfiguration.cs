using AngularApp_freetrial.Server.Modules.Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AngularApp_freetrial.Server.Modules.Catalog.Data;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories", "catalog");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.Slug)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc);

        // PostgreSQL system column 'xmin' for optimistic concurrency
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasDatabaseName("ux_categories_slug");
    }
}
