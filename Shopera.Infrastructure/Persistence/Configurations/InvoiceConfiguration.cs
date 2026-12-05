using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shopera.Domain.Entities;
using Shopera.Domain.Enums;

namespace Shopera.Infrastructure.Persistence.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices", table =>
        {
            table.HasCheckConstraint("CK_Invoices_TotalAmount_NonNegative", "[TotalAmount] >= 0");
            table.HasCheckConstraint("CK_Invoices_Status_Valid", "[Status] BETWEEN 1 AND 3");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TotalAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>()
            .HasDefaultValue(InvoiceStatus.Pending).IsRequired();
        builder.Property(x => x.InvoiceDate).IsRequired();
        builder.HasIndex(x => x.OrderId).IsUnique();
        builder.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.InvoiceDetails).HasField("_invoiceDetails");
    }
}
