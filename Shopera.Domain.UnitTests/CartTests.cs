using Shopera.Domain.Common;
using Shopera.Domain.Entities;
using Xunit;

namespace Shopera.Domain.UnitTests;

public sealed class CartTests
{
    [Fact]
    public void CreateForUser_RequiresAuthenticatedOwner()
    {
        Assert.Throws<DomainException>(() => Cart.CreateForUser(""));
    }

    [Fact]
    public void AddProduct_MergesDuplicateLinesAndChecksAvailableStock()
    {
        var cart = Cart.CreateForUser("user-123");

        cart.AddProduct(productId: 5, quantity: 2, availableStock: 5);
        cart.AddProduct(productId: 5, quantity: 1, availableStock: 5);

        var item = Assert.Single(cart.CartItems);
        Assert.Equal(3, item.Quantity);
        Assert.Throws<DomainException>(() => cart.AddProduct(5, 3, 5));
        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public void AddProduct_RejectsNonPositiveQuantity()
    {
        var cart = Cart.CreateForUser("user-123");

        Assert.Throws<DomainException>(() => cart.AddProduct(5, 0, 5));
        Assert.Empty(cart.CartItems);
    }
}
