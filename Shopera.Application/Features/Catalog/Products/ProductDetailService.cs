using Shopera.Application.DTOs.Product;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;

namespace Shopera.Application.Features.Catalog.Products;

public sealed class ProductDetailService(IProductRepository products, IUnitOfWork unitOfWork) : IProductDetailService
{
    public async Task<ProductDetailDto> CreateAsync(CreateProductDetailDto dto, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException("Product was not found.");
        var detail = product.AddDetail(dto.Key, dto.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(detail);
    }

    public async Task<IReadOnlyList<ProductDetailDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var aggregates = await products.GetAllAsync(cancellationToken);
        return aggregates.SelectMany(x => x.ProductDetails).Select(Map).ToArray();
    }

    public async Task<ProductDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByDetailIdAsync(id, cancellationToken);
        var detail = product?.ProductDetails.SingleOrDefault(x => x.Id == id);
        return detail is null ? null : Map(detail);
    }

    public async Task<IReadOnlyList<ProductDetailDto>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(productId, cancellationToken)
            ?? throw new KeyNotFoundException("Product was not found.");
        return product.ProductDetails.Select(Map).ToArray();
    }

    public async Task<bool> UpdateAsync(UpdateProductDetailDto dto, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByDetailIdAsync(dto.Id, cancellationToken);
        if (product is null) return false;
        if (product.Id != dto.ProductId)
            throw new DomainException("A product detail cannot be moved to another product.");
        product.UpdateDetail(dto.Id, dto.Key, dto.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByDetailIdAsync(id, cancellationToken);
        if (product is null) return false;
        product.RemoveDetail(id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static ProductDetailDto Map(Shopera.Domain.Entities.ProductDetail detail) => new()
    {
        Id = detail.Id, ProductId = detail.ProductId, Key = detail.Key, Value = detail.Value
    };
}
