using Shopera.Application.DTOs.Product;

namespace Shopera.Application.Features.Catalog.Products;

public interface IProductDetailService
{
    Task<ProductDetailDto> CreateAsync(CreateProductDetailDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductDetailDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ProductDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductDetailDto>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateProductDetailDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
