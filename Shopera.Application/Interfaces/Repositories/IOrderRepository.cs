using Shopera.Domain.Entities;

namespace Shopera.Application.Interfaces.Repositories;

/// <summary>Persistence port for the Order aggregate root.</summary>
public interface IOrderRepository
{
    Task<Order> AddAsync(Order order, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Order?> GetByCheckoutRequestKeyAsync(string userId, string requestKey, CancellationToken cancellationToken = default);
    Task<Order?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default);
    void Delete(Order order);
}
