using Microsoft.EntityFrameworkCore;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Repositories;

public sealed class OrderRepository(ApplicationDbContext context) : IOrderRepository
{
    private IQueryable<Order> AggregateQuery() => context.Orders.Include(x => x.OrderDetails);

    public async Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await context.Orders.AddAsync(order, cancellationToken);
        return order;
    }

    public async Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await AggregateQuery().AsNoTracking().ToListAsync(cancellationToken);

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Order?> GetByCheckoutRequestKeyAsync(
        string userId, string requestKey, CancellationToken cancellationToken = default) =>
        context.Orders
            .FromSqlInterpolated($"""
                SELECT * FROM [Orders] WITH (UPDLOCK, HOLDLOCK)
                WHERE [UserId] = {userId} AND [CheckoutRequestKey] = {requestKey}
                """)
            .Include(order => order.OrderDetails)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Order?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.OrderDetails.Any(d => d.Id == detailId), cancellationToken);


    public void Delete(Order order) => context.Orders.Remove(order);
}
