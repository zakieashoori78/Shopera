using Shopera.Domain.Common;
using Shopera.Domain.Entities;
using Shopera.Domain.Events;
using Xunit;

namespace Shopera.Domain.UnitTests;

public sealed class ProductTests
{
    [Fact]
    public void Create_NormalizesTitleAndDescription_AndRoundsPrice()
    {
        var product = Product.Create("  Mechanical Keyboard  ", "  Compact keyboard  ", 129.995m, 8);

        Assert.Equal("Mechanical Keyboard", product.Title);
        Assert.Equal("Compact keyboard", product.Description);
        Assert.Equal(130.00m, product.Price);
        Assert.Equal(8, product.Stock);
    }

    [Theory]
    [InlineData("", "Description", 10.0, 1)]
    [InlineData("Valid title", "", 10.0, 1)]
    [InlineData("Valid title", "Description", 0.0, 1)]
    [InlineData("Valid title", "Description", 10.0, -1)]
    public void Create_RejectsInvalidValues(string title, string description, double price, int stock)
    {
        Assert.Throws<DomainException>(() => Product.Create(title, description, (decimal)price, stock));
    }

    [Fact]
    public void ChangeStock_RaisesDomainEventOnlyWhenValueChanges()
    {
        var product = Product.Create("Mouse", "Wireless mouse", 20, 10);

        product.ChangeStock(10);
        Assert.Empty(product.DomainEvents);

        product.ChangeStock(7);

        var stockEvent = Assert.IsType<ProductStockChangedDomainEvent>(Assert.Single(product.DomainEvents));
        Assert.Equal(10, stockEvent.PreviousStock);
        Assert.Equal(7, stockEvent.CurrentStock);
    }

    [Fact]
    public void DecreaseStock_RejectsInsufficientInventory()
    {
        var product = Product.Create("Mouse", "Wireless mouse", 20, 2);

        Assert.Throws<DomainException>(() => product.DecreaseStock(3));
        Assert.Equal(2, product.Stock);
        Assert.Empty(product.DomainEvents);
    }

    [Fact]
    public void AddDetail_RejectsDuplicateKeysIgnoringCase()
    {
        var product = Product.Create("Mouse", "Wireless mouse", 20, 2);
        product.AddDetail("Color", "Black");

        Assert.Throws<DomainException>(() => product.AddDetail(" color ", "White"));
    }
}
