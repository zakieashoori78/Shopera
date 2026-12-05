using Shopera.Domain.Common;
using Shopera.Domain.Entities;
using Shopera.Domain.Enums;
using Shopera.Domain.Events;
using Xunit;

namespace Shopera.Domain.UnitTests;

public sealed class OrderTests
{
    [Fact]
    public void Create_RequiresOwner()
    {
        Assert.Throws<DomainException>(() => Order.Create(" "));
    }

    [Fact]
    public void AddItem_RecalculatesPurchaseSnapshotTotal()
    {
        var order = Order.Create("user-123");

        order.AddItem(productId: 10, quantity: 2, unitPrice: 12.50m);
        order.AddItem(productId: 11, quantity: 3, unitPrice: 4m);

        Assert.Equal(37.00m, order.TotalPrice);
        Assert.Equal(2, order.OrderDetails.Count);
    }

    [Fact]
    public void StatusTransitions_RaiseEventsAndPreventEditingAfterPayment()
    {
        var order = Order.Create("user-123");
        order.AddItem(10, 1, 15m);

        order.MarkAsPaid();

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.IsType<OrderStatusChangedDomainEvent>(Assert.Single(order.DomainEvents));
        Assert.Throws<DomainException>(() => order.AddItem(12, 1, 5m));
    }

    [Fact]
    public void InvalidStatusTransition_IsRejected()
    {
        var order = Order.Create("user-123");

        Assert.Throws<DomainException>(() => order.StartProcessing());
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
    }

    [Fact]
    public void Create_StoresCheckoutRequestKeyForIdempotentCheckout()
    {
        var order = Order.Create("user-123", "checkout-attempt-001");

        Assert.Equal("checkout-attempt-001", order.CheckoutRequestKey);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("invalid\nkey")]
    public void Create_RejectsInvalidCheckoutRequestKey(string requestKey)
    {
        Assert.Throws<DomainException>(() => Order.Create("user-123", requestKey));
    }

    [Fact]
    public void Create_RejectsCheckoutRequestKeyLongerThan128Characters()
    {
        Assert.Throws<DomainException>(() => Order.Create("user-123", new string('k', 129)));
    }

    [Fact]
    public void CompletedOrderCannotBeCancelled()
    {
        var order = Order.Create("user-123");
        order.MarkAsPaid();
        order.StartProcessing();
        order.MarkAsShipped();
        order.Complete();

        Assert.Throws<DomainException>(() => order.Cancel());
        Assert.Equal(OrderStatus.Completed, order.Status);
    }
}
