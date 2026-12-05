using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Shopera.Application.Features.Billing.Invoices;
using Shopera.Application.Features.Catalog.Products;
using Shopera.Application.Features.Checkout;
using Shopera.Application.Features.Ordering.Orders;
using Shopera.Application.Features.Shopping.Cart;
using Shopera.Application.Validators.User;

namespace Shopera.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<RegisterDtoValidator>();

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductDetailService, ProductDetailService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderDetailService, OrderDetailService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IInvoiceDetailService, InvoiceDetailService>();

        return services;
    }
}
