using Shopera.Application.DTOs.Product;
using Shopera.Application.DTOs.User;
using Shopera.Application.Validators.Product;
using Shopera.Application.Validators.User;
using Xunit;

namespace Shopera.Application.UnitTests;

public sealed class ValidatorTests
{
    [Fact]
    public void CreateProductValidator_AcceptsValidProduct()
    {
        var validator = new CreateProductDtoValidator();
        var dto = new CreateProductDto
        {
            Title = "Mechanical Keyboard",
            Description = "Compact wireless keyboard",
            Price = 129.99m,
            Stock = 10,
            CategoryId = 2
        };

        var result = validator.Validate(dto);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateProductValidator_RejectsInvalidPriceStockAndCategory()
    {
        var validator = new CreateProductDtoValidator();
        var dto = new CreateProductDto
        {
            Title = "Keyboard",
            Description = "Description",
            Price = 0m,
            Stock = -1,
            CategoryId = 0
        };

        var result = validator.Validate(dto);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(dto.Price));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(dto.Stock));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(dto.CategoryId));
    }

    [Fact]
    public void RegisterValidator_RejectsWeakPasswordAndMismatchedConfirmation()
    {
        var validator = new RegisterDtoValidator();
        var dto = new RegisterDto
        {
            FirstName = "Ali",
            LastName = "Ahmadi",
            UserName = "ali.user",
            Email = "ali@example.com",
            Password = "weak",
            ConfirmPassword = "different"
        };

        var result = validator.Validate(dto);

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(dto.Password));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(dto.ConfirmPassword));
    }

    [Fact]
    public void LoginValidator_RejectsMissingCredentials()
    {
        var validator = new LoginDtoValidator();
        var result = validator.Validate(new LoginDto());

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginDto.UserName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(LoginDto.Password));
    }
}
