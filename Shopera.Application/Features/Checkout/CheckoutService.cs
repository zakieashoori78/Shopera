using System.Data;
using Shopera.Application.DTOs.Checkout;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Domain.Common;
using Shopera.Domain.Entities;

namespace Shopera.Application.Features.Checkout;

/// <summary>Coordinates checkout as one database transaction across Cart, Product, Order and Invoice aggregates.</summary>
public sealed class CheckoutService(
    ICartRepository carts,
    IProductRepository products,
    IOrderRepository orders,
    IInvoiceRepository invoices,
    IUnitOfWork unitOfWork) : ICheckoutService
{
    public async Task<CheckoutResultDto> CheckoutAsync(string userId, string requestKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(requestKey) || requestKey.Length > 128 ||
            requestKey.Any(character => char.IsControl(character)))
            throw new DomainException("A valid Idempotency-Key header is required (1-128 printable characters).");

        // SERIALIZABLE plus the filtered (UserId, CheckoutRequestKey) index protects
        // the empty-key range as well as existing keys across concurrent API replicas.
        await using var transaction = await unitOfWork.BeginTransactionAsync(
            cancellationToken, IsolationLevel.Serializable);
        try
        {
            var existingOrder = await orders.GetByCheckoutRequestKeyAsync(userId, requestKey.Trim(), cancellationToken);
            if (existingOrder is not null)
            {
                var existingInvoice = await invoices.GetByOrderIdAsync(existingOrder.Id, cancellationToken)
                    ?? throw new InvalidOperationException("An idempotent checkout order exists without its invoice.");
                await transaction.CommitAsync(cancellationToken);
                return new CheckoutResultDto
                {
                    OrderId = existingOrder.Id,
                    InvoiceId = existingInvoice.Id,
                    TotalPrice = existingInvoice.TotalAmount
                };
            }
            var cart = await carts.GetByUserIdAsync(userId, cancellationToken)
                ?? throw new DomainException("Cart was not found.");
            var items = cart.CartItems.ToArray();
            if (items.Length == 0) throw new DomainException("Cart is empty.");

            var productById = new Dictionary<int, Product>();
            decimal total = 0m;
            foreach (var item in items)
            {
                var product = await products.GetByIdAsync(item.ProductId, cancellationToken)
                    ?? throw new DomainException($"Product '{item.ProductId}' was not found.");
                if (product.Stock < item.Quantity)
                    throw new DomainException($"Insufficient stock for product '{product.Title}'.");
                productById.Add(product.Id, product);
                total = checked(total + checked(product.Price * item.Quantity));
            }

            var order = Order.Create(userId, requestKey.Trim());
            foreach (var item in items)
            {
                var product = productById[item.ProductId];
                order.AddItem(product.Id, item.Quantity, product.Price);
                product.DecreaseStock(item.Quantity);
            }
            await orders.AddAsync(order, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken); // Generates the Order identity inside the open transaction.

            var invoice = Invoice.CreateForOrder(order, total);
            foreach (var item in items)
            {
                var product = productById[item.ProductId];
                invoice.AddLine(product.Id, item.Quantity, product.Price);
            }
            await invoices.AddAsync(invoice, cancellationToken);
            cart.Clear();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new CheckoutResultDto { OrderId = order.Id, InvoiceId = invoice.Id, TotalPrice = total };
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
