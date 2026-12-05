using Shopera.Application.DTOs.Invoice;
using Shopera.Domain.Enums;

namespace Shopera.Application.Features.Billing.Invoices;

public interface IInvoiceService
{
    Task<InvoiceDto> CreateAsync(CreateInvoiceDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<InvoiceDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<InvoiceDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> UpdateStatusAsync(int id, InvoiceStatus status, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
