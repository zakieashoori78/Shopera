using Shopera.Application.DTOs.Order;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;

namespace Shopera.Application.Features.Ordering.Orders;

public sealed class OrderDetailService(
    IOrderRepository orders,
    IProductRepository products,
    IUnitOfWork unitOfWork) : IOrderDetailService
{
    public async Task<OrderDetailDto> CreateAsync(CreateOrderDetailDto dto, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(dto.OrderId, cancellationToken)
            ?? throw new DomainException("Order was not found.");
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new DomainException("Product was not found.");
        var detail = order.AddItem(dto.ProductId, dto.Count, product.Price);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(detail);
    }

    public async Task<IReadOnlyList<OrderDetailDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var aggregates = await orders.GetAllAsync(cancellationToken);
        return aggregates.SelectMany(x => x.OrderDetails).Select(Map).ToArray();
    }

    public async Task<OrderDetailDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByDetailIdAsync(id, cancellationToken);
        var detail = order?.OrderDetails.SingleOrDefault(x => x.Id == id);
        return detail is null ? null : Map(detail);
    }

    public async Task<IReadOnlyList<OrderDetailDto>> GetByOrderIdAsync(int orderId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(orderId, cancellationToken)
            ?? throw new DomainException("Order was not found.");
        return order.OrderDetails.Select(Map).ToArray();
    }

    public async Task<bool> UpdateAsync(UpdateOrderDetailDto dto, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByDetailIdAsync(dto.Id, cancellationToken);
        if (order is null) return false;
        if (order.Id != dto.OrderId)
            throw new DomainException("An order detail cannot be moved to another order.");
        var product = await products.GetByIdAsync(dto.ProductId, cancellationToken)
            ?? throw new DomainException("Product was not found.");
        order.UpdateItem(dto.Id, dto.ProductId, dto.Count, product.Price);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByDetailIdAsync(id, cancellationToken);
        if (order is null) return false;
        order.RemoveItem(id);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static OrderDetailDto Map(Shopera.Domain.Entities.OrderDetail detail) => new()
    {
        Id = detail.Id, OrderId = detail.OrderId, ProductId = detail.ProductId,
        Count = detail.Count, Price = detail.Price
    };
}
