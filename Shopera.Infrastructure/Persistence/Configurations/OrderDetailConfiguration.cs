using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Domain.Entities;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class OrderDetailConfiguration : IEntityTypeConfiguration<OrderDetail>
{
    public void Configure(EntityTypeBuilder<OrderDetail> builder)
    {
        builder.ToTable("OrderDetails", table =>
        {
            table.HasCheckConstraint("CK_OrderDetails_Count_Positive", "[Count] > 0");
            table.HasCheckConstraint("CK_OrderDetails_Price_Positive", "[Price] > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Price).HasPrecision(18, 2).IsRequired();
        builder.Ignore(x => x.LineTotal);
        builder.HasOne(x => x.Order).WithMany(x => x.OrderDetails).HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany(x => x.OrderDetails).HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.OrderId);
        builder.HasIndex(x => x.ProductId);
    }
}
