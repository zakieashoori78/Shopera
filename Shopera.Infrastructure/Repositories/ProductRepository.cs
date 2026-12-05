using Microsoft.EntityFrameworkCore;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Repositories;

public sealed class ProductRepository(ApplicationDbContext context) : IProductRepository
{
    private IQueryable<Product> AggregateQuery() => context.Products
        .Include(x => x.Category)
        .Include(x => x.Images)
        .Include(x => x.ProductDetails)
        .AsSplitQuery();

    public async Task<Product> AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        await context.Products.AddAsync(product, cancellationToken);
        return product;
    }

    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await AggregateQuery().AsNoTracking().ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = AggregateQuery().AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(product => product.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Product?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.ProductDetails.Any(d => d.Id == detailId), cancellationToken);

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> SearchPagedAsync(
        string query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        query = query.Trim();
        var filtered = context.Products.AsNoTracking()
            .Include(product => product.Category)
            .Include(product => product.Images)
            .Where(product => product.Title.Contains(query) ||
                              product.Description.Contains(query) ||
                              (product.Category != null && product.Category.Name.Contains(query)));

        var totalCount = await filtered.CountAsync(cancellationToken);
        var items = await filtered
            .OrderBy(product => product.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Update(Product product)
    {
        if (context.Entry(product).State == EntityState.Detached) context.Products.Update(product);
    }

    public void Delete(Product product) => context.Products.Remove(product);
}
