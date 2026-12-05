using Shopera.Domain.Entities;

namespace Shopera.Application.Interfaces.Repositories;

/// <summary>Persistence port for the Product aggregate root.</summary>
public interface IProductRepository
{
    Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Product?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchPagedAsync(
        string query, int page, int pageSize, CancellationToken cancellationToken = default);
    void Update(Product product);
    void Delete(Product product);
}
