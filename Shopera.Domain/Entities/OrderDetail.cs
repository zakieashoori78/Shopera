using Shopera.Domain.Common;

namespace Shopera.Domain.Entities;

/// <summary>Immutable purchase-time line belonging to an Order aggregate.</summary>
public sealed class OrderDetail : Entity<int>
{
    private OrderDetail() { } // EF Core

    public int OrderId { get; private set; }
    public int ProductId { get; private set; }
    public int Count { get; private set; }
    public decimal Price { get; private set; }
    public decimal LineTotal => decimal.Round(Price * Count, 2, MidpointRounding.ToEven);
    public Order Order { get; private set; } = null!;
    public Product Product { get; private set; } = null!;

    internal static OrderDetail Create(Order order, int productId, int count, decimal price)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (count <= 0) throw new DomainException("Order quantity must be greater than zero.");
        if (price <= 0m) throw new DomainException("Purchase-time price must be greater than zero.");

        return new OrderDetail
        {
            Order = order,
            OrderId = order.Id,
            ProductId = productId,
            Count = count,
            Price = decimal.Round(price, 2, MidpointRounding.ToEven)
        };
    }

    internal void Update(int productId, int count, decimal price)
    {
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (count <= 0) throw new DomainException("Order quantity must be greater than zero.");
        if (price <= 0m) throw new DomainException("Purchase-time price must be greater than zero.");
        ProductId = productId;
        Count = count;
        Price = decimal.Round(price, 2, MidpointRounding.ToEven);
    }
}
