using Shopera.Domain.Common;
using Shopera.Domain.Enums;
using Shopera.Domain.Events;

namespace Shopera.Domain.Entities;

/// <summary>Order aggregate root. Lines are immutable purchase-time snapshots.</summary>
public sealed class Order : AggregateRoot<int>
{
    private readonly List<OrderDetail> _orderDetails = [];

    private Order() { } // EF Core

    public string UserId { get; private set; } = string.Empty;
    public string? CheckoutRequestKey { get; private set; }
    public decimal TotalPrice { get; private set; }
    public DateTime CreateDate { get; private set; }
    public OrderStatus Status { get; private set; } = OrderStatus.PendingPayment;
    public IReadOnlyCollection<OrderDetail> OrderDetails => _orderDetails.AsReadOnly();

    public static Order Create(string userId, string? checkoutRequestKey = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new DomainException("An order must belong to a user.");
        if (checkoutRequestKey is not null &&
            (string.IsNullOrWhiteSpace(checkoutRequestKey) ||
             checkoutRequestKey.Length > 128 ||
             checkoutRequestKey.Any(character => char.IsControl(character))))
            throw new DomainException("Checkout request key must contain 1 to 128 printable characters.");

        return new Order
        {
            UserId = userId.Trim(),
            CheckoutRequestKey = checkoutRequestKey?.Trim(),
            CreateDate = DateTime.UtcNow,
            Status = OrderStatus.PendingPayment
        };
    }

    public OrderDetail AddItem(int productId, int quantity, decimal unitPrice)
    {
        EnsureEditable();
        if (productId <= 0) throw new DomainException("Product identifier must be positive.");
        if (quantity <= 0) throw new DomainException("Order quantity must be greater than zero.");
        if (unitPrice <= 0m) throw new DomainException("Unit price must be greater than zero.");

        var detail = OrderDetail.Create(this, productId, quantity, unitPrice);
        _orderDetails.Add(detail);
        RecalculateTotal();
        return detail;
    }

    public void RemoveItem(int orderDetailId)
    {
        EnsureEditable();
        var detail = _orderDetails.SingleOrDefault(x => x.Id == orderDetailId)
            ?? throw new DomainException("Order detail was not found.");
        _orderDetails.Remove(detail);
        RecalculateTotal();
    }

    public void UpdateItem(int orderDetailId, int productId, int quantity, decimal unitPrice)
    {
        EnsureEditable();
        var detail = _orderDetails.SingleOrDefault(x => x.Id == orderDetailId)
            ?? throw new DomainException("Order detail was not found.");
        detail.Update(productId, quantity, unitPrice);
        RecalculateTotal();
    }

    public void RecalculateTotal() =>
        TotalPrice = decimal.Round(_orderDetails.Sum(x => x.LineTotal), 2, MidpointRounding.ToEven);

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.PendingPayment)
            throw new DomainException("Only a pending-payment order can be marked as paid.");
        ChangeStatus(OrderStatus.Paid);
    }

    public void StartProcessing()
    {
        if (Status != OrderStatus.Paid)
            throw new DomainException("Only a paid order can enter processing.");
        ChangeStatus(OrderStatus.Processing);
    }

    public void MarkAsShipped()
    {
        if (Status != OrderStatus.Processing)
            throw new DomainException("Only a processing order can be shipped.");
        ChangeStatus(OrderStatus.Shipped);
    }

    public void Complete()
    {
        if (Status != OrderStatus.Shipped)
            throw new DomainException("Only a shipped order can be completed.");
        ChangeStatus(OrderStatus.Completed);
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Shipped or OrderStatus.Completed or OrderStatus.Cancelled)
            throw new DomainException("This order can no longer be cancelled.");
        ChangeStatus(OrderStatus.Cancelled);
    }

    public void EnsureCanBeDeleted()
    {
        if (Status != OrderStatus.PendingPayment)
            throw new DomainException("Only a pending-payment order can be deleted.");
    }

    private void EnsureEditable()
    {
        if (Status != OrderStatus.PendingPayment)
            throw new DomainException("Order lines cannot be changed after payment processing begins.");
    }

    private void ChangeStatus(OrderStatus status)
    {
        var previous = Status;
        Status = status;
        AddDomainEvent(new OrderStatusChangedDomainEvent(Id, previous, status, DateTime.UtcNow));
    }
}
