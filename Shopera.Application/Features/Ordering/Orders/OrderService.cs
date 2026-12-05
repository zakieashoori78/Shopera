using Shopera.Application.DTOs.Order;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;

namespace Shopera.Application.Features.Ordering.Orders;

public sealed class OrderService(IOrderRepository orders, IUnitOfWork unitOfWork) : IOrderService
{
    public async Task<OrderDto> CreateAsync(CreateOrderDto dto, CancellationToken cancellationToken = default)
    {
        var order = Shopera.Domain.Entities.Order.Create(dto.UserId);
        await orders.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(order);
    }

    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await orders.GetAllAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<OrderDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        return order is null ? null : Map(order);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        if (order is null) return false;
        order.EnsureCanBeDeleted();
        orders.Delete(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static OrderDto Map(Shopera.Domain.Entities.Order order) => new()
    {
        Id = order.Id, UserId = order.UserId, TotalPrice = order.TotalPrice, CreateDate = order.CreateDate
    };
}
