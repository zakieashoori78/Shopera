using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Domain.Entities;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ImageUrl).HasMaxLength(2048).IsRequired();
        builder.HasIndex(x => x.ProductId);
        // ProductConfiguration owns the Product -> Images relationship.
        // A unique index on nvarchar(2048) exceeds SQL Server's index-key size limit.
    }
}
