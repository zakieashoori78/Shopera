using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Domain.Entities;
using Shopera.Domain.Enums;
using Shopera.Infrastructure.Identity;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders", table =>
        {
            table.HasCheckConstraint("CK_Orders_TotalPrice_NonNegative", "[TotalPrice] >= 0");
            table.HasCheckConstraint("CK_Orders_Status_Valid", "[Status] BETWEEN 1 AND 6");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.CheckoutRequestKey).HasMaxLength(128);
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2);
        builder.Property(x => x.Status).HasConversion<int>()
            .HasDefaultValue(OrderStatus.PendingPayment).IsRequired();
        builder.Property(x => x.CreateDate).IsRequired();
        builder.HasOne<DanisaIdentityUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.OrderDetails).HasField("_orderDetails");
        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => new { x.UserId, x.CheckoutRequestKey })
            .IsUnique()
            .HasFilter("[CheckoutRequestKey] IS NOT NULL");
    }
}
