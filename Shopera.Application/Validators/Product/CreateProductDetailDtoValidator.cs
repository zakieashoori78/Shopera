using FluentValidation;
using Shopera.Application.DTOs.Product;

namespace Shopera.Application.Validators.Product;

public sealed class CreateProductDetailDtoValidator : AbstractValidator<CreateProductDetailDto>
{
    public CreateProductDetailDtoValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Value).NotEmpty().MaximumLength(1000);
    }
}
