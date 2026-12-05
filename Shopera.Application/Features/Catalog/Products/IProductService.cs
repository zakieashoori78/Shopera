using Shopera.Application.DTOs.Product;
using Shopera.Application.DTOs.Common;

namespace Shopera.Application.Features.Catalog.Products;

public interface IProductService
{
    Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<ProductDto>> GetPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResponse<ProductDto>> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateProductDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
