using FluentValidation;
using Shopera.Application.DTOs.Cart;

namespace Shopera.Application.Validators.Cart;

public sealed class AddToCartDtoValidator : AbstractValidator<AddToCartDto>
{
    public AddToCartDtoValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
