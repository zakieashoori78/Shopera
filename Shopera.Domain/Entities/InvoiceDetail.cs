using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Immutable financial line belonging to an Invoice aggregate.</summary>
public sealed class InvoiceDetail : Entity<int>
{
    private InvoiceDetail() { } // EF Core

    public int InvoiceId { get; private set; }
    public int ProductId { get; private set; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TotalPrice { get; private set; }
    public Invoice Invoice { get; private set; } = null!;
    public Product Product { get; private set; } = null!;

    internal static InvoiceDetail Create(Invoice invoice, int productId, int quantity, decimal unitPrice)
    {
        ArgumentNullException.ThrowIfNull(invoice);
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (quantity <= 0) throw new DomainException("Invoice quantity must be greater than zero.");
        if (unitPrice <= 0m) throw new DomainException("Invoice unit price must be greater than zero.");

        var normalizedPrice = decimal.Round(unitPrice, 2, MidpointRounding.ToEven);
        return new InvoiceDetail
        {
            Invoice = invoice,
            InvoiceId = invoice.Id,
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = normalizedPrice,
            TotalPrice = decimal.Round(normalizedPrice * quantity, 2, MidpointRounding.ToEven)
        };
    }

    internal void Update(int productId, int quantity, decimal unitPrice)
    {
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (quantity <= 0) throw new DomainException("Invoice quantity must be greater than zero.");
        if (unitPrice <= 0m) throw new DomainException("Invoice unit price must be greater than zero.");
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = decimal.Round(unitPrice, 2, MidpointRounding.ToEven);
        TotalPrice = decimal.Round(UnitPrice * Quantity, 2, MidpointRounding.ToEven);
    }
}
