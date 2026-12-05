using Shopera.Domain.Entities;

namespace Shopera.Application.Interfaces.Repositories;

/// <summary>Persistence port for the Cart aggregate root.</summary>
public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<Cart?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Cart> AddAsync(Cart cart, CancellationToken cancellationToken = default);
}
