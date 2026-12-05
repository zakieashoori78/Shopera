using Shopera.Application.DTOs.Invoice;

namespace Shopera.Application.Features.Billing.Invoices;

public interface IInvoiceDetailService
{
    Task<InvoiceDetailDto> CreateAsync(CreateInvoiceDetailDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceDetailDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<InvoiceDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceDetailDto>> GetByInvoiceIdAsync(int invoiceId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateInvoiceDetailDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
