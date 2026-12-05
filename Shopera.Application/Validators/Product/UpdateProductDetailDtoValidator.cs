using FluentValidation;
using Shopera.Application.DTOs.Product;

namespace Shopera.Application.Validators.Product;

public sealed class UpdateProductDetailDtoValidator : AbstractValidator<UpdateProductDetailDto>
{
    public UpdateProductDetailDtoValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Value).NotEmpty().MaximumLength(1000);
    }
}
