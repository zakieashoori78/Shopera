using Microsoft.EntityFrameworkCore;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Persistence;

namespace Shopera.Infrastructure.Repositories;

public sealed class InvoiceRepository(ApplicationDbContext context) : IInvoiceRepository
{
    private IQueryable<Invoice> AggregateQuery() => context.Invoices
        .Include(x => x.Order)
        .Include(x => x.InvoiceDetails);

    public async Task<Invoice> AddAsync(Invoice invoice, CancellationToken cancellationToken = default)
    {
        await context.Invoices.AddAsync(invoice, cancellationToken);
        return invoice;
    }

    public async Task<IReadOnlyList<Invoice>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await AggregateQuery().AsNoTracking().ToListAsync(cancellationToken);

    public Task<Invoice?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Invoice?> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.OrderId == orderId, cancellationToken);

    public Task<Invoice?> GetByDetailIdAsync(int detailId, CancellationToken cancellationToken = default) =>
        AggregateQuery().FirstOrDefaultAsync(x => x.InvoiceDetails.Any(d => d.Id == detailId), cancellationToken);

    public void Update(Invoice invoice)
    {
        if (context.Entry(invoice).State == EntityState.Detached) context.Invoices.Update(invoice);
    }

    public void Delete(Invoice invoice) => context.Invoices.Remove(invoice);
}
