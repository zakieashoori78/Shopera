using Shopera.Application.DTOs.Invoice;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;

namespace Shopera.Application.Features.Billing.Invoices;

public sealed class InvoiceDetailService(
    IInvoiceRepository invoices,
    IProductRepository products,
    IUnitOfWork unitOfWork) : IInvoiceDetailService
{
    public async Task<InvoiceDetailDto> CreateAsync(CreateInvoiceDetailDto dto, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(dto.InvoiceId, cancellationToken)
            ?? throw new DomainException("Invoice was not found.");
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new DomainException("Product was not found.");
        var detail = invoice.AddLine(dto.ProductId, dto.Quantity, product.Price);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(detail);
    }

    public async Task<IReadOnlyList<InvoiceDetailDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var aggregates = await invoices.GetAllAsync(cancellationToken);
        return aggregates.SelectMany(x => x.InvoiceDetails).Select(Map).ToArray();
    }

    public async Task<InvoiceDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByDetailIdAsync(id, cancellationToken);
        var detail = invoice?.InvoiceDetails.SingleOrDefault(x => x.Id == id);
        return detail is null ? null : Map(detail);
    }

    public async Task<IReadOnlyList<InvoiceDetailDto>> GetByInvoiceIdAsync(int invoiceId, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByIdAsync(invoiceId, cancellationToken)
            ?? throw new DomainException("Invoice was not found.");
        return invoice.InvoiceDetails.Select(Map).ToArray();
    }

    public async Task<bool> UpdateAsync(UpdateInvoiceDetailDto dto, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByDetailIdAsync(dto.Id, cancellationToken);
        if (invoice is null) return false;
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new DomainException("Product was not found.");
        invoice.UpdateLine(dto.Id, dto.ProductId, dto.Quantity, product.Price);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var invoice = await invoices.GetByDetailIdAsync(id, cancellationToken);
        if (invoice is null) return false;
        invoice.RemoveLine(id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static InvoiceDetailDto Map(Shopera.Domain.Entities.InvoiceDetail detail) => new()
    {
        Id = detail.Id, InvoiceId = detail.InvoiceId, ProductId = detail.ProductId,
        Quantity = detail.Quantity, UnitPrice = detail.UnitPrice, TotalPrice = detail.TotalPrice
    };
}
