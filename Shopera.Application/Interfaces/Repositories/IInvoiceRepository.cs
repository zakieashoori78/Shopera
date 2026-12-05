using Shopera.Domain.Entities;

namespace Shopera.Application.Interfaces.Repositories;

/// <summary>Persistence port for the Invoice aggregate root.</summary>
public interface IInvoiceRepository
{
    Task<Invoice> AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Invoice>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Invoice?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default);
    void Update(Invoice invoice);
    void Delete(Invoice invoice);
}
