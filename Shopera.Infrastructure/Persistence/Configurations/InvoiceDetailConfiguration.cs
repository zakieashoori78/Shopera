using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Domain.Entities;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class InvoiceDetailConfiguration : IEntityTypeConfiguration<InvoiceDetail>
{
    public void Configure(EntityTypeBuilder<InvoiceDetail> builder)
    {
        builder.ToTable("InvoiceDetails", table =>
        {
            table.HasCheckConstraint("CK_InvoiceDetails_Quantity_Positive", "[Quantity] > 0");
            table.HasCheckConstraint("CK_InvoiceDetails_UnitPrice_Positive", "[UnitPrice] > 0");
            table.HasCheckConstraint("CK_InvoiceDetails_TotalPrice_NonNegative", "[TotalPrice] >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.TotalPrice).HasPrecision(18, 2).IsRequired();
        builder.HasOne(x => x.Invoice).WithMany(x => x.InvoiceDetails).HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.InvoiceId);
        builder.HasIndex(x => x.ProductId);
    }
}
