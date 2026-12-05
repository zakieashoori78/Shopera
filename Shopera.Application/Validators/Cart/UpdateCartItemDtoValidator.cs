using FluentValidation;
using Shopera.Application.DTOs.Cart;

namespace Shopera.Application.Validators.Cart;

public sealed class UpdateCartItemDtoValidator : AbstractValidator<UpdateCartItemDto>
{
    public UpdateCartItemDtoValidator()
    {
        RuleFor(x => x.CartItemId).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
