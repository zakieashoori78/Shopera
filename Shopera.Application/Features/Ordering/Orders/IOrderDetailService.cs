using Shopera.Application.DTOs.Order;

namespace Shopera.Application.Features.Ordering.Orders;

public interface IOrderDetailService
{
    Task<OrderDetailDto> CreateAsync(CreateOrderDetailDto dto, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDetailDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<OrderDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OrderDetailDto>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(UpdateOrderDetailDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
