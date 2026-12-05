using Shopera.Application.DTOs.Invoice;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;
using Shopera.Domain.Enums;

namespace Shopera.Application.Features.Billing.Invoices;

public sealed class InvoiceService(
    IInvoiceRepository invoices,
    IOrderRepository orders,
    IUnitOfWork unitOfWork) : IInvoiceService
{
    public async Task<InvoiceDto> CreateAsync(CreateInvoiceDto dto, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(dto.OrderId, cancellationToken)
            ?? throw new DomainException("Order was not found.");
        var invoice = Shopera.Domain.Entities.Invoice.CreateForOrder(order, order.TotalPrice);
        await invoices.AddAsync(invoice, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(invoice);
    }

    public async Task<IReadOnlyList<InvoiceDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await invoices.GetAllAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(id, cancellationToken);
        return invoice is null ? null : Map(invoice);
    }

    public async Task<bool> UpdateStatusAsync(int id, InvoiceStatus status, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(id, cancellationToken);
        if (invoice is null) return false;
        switch (status)
        {
            case InvoiceStatus.Paid: invoice.MarkAsPaid(); break;
            case InvoiceStatus.Cancelled: invoice.Cancel(); break;
            case InvoiceStatus.Pending: throw new DomainException("An invoice cannot be reset to Pending.");
            default: throw new ArgumentOutOfRangeException(nameof(status));
        }
        invoices.Update(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(id, cancellationToken);
        if (invoice is null) return false;
        invoice.EnsureCanBeDeleted();
        invoices.Delete(invoice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static InvoiceDto Map(Shopera.Domain.Entities.Invoice invoice) => new()
    {
        Id = invoice.Id, OrderId = invoice.OrderId, TotalAmount = invoice.TotalAmount,
        InvoiceDate = invoice.InvoiceDate, Status = invoice.Status
    };
}
