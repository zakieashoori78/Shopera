using Microsoft.EntityFrameworkCore;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Repositories;

public sealed class CartRepository(ApplicationDbContext context) : ICartRepository
{
    private IQueryable<Cart> AggregateQuery() => context.Carts
        .Include(x => x.CartItems)
        .ThenInclude(x => x.Product);

    public Task<Cart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

    public Task<Cart?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await context.Carts.AddAsync(cart, cancellationToken);
        return cart;
    }

}
