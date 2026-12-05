using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shopera.Application.Interfaces.Persistence;
using Shopera.Application.Interfaces.Events;
using Shopera.Application.Interfaces.Repositories;
using Shopera.Application.Features.Identity.Authentication;
using Shopera.Infrastructure.Identity;
using Shopera.Infrastructure.Health;
using Shopera.Infrastructure.Persistence;
using Shopera.Infrastructure.Persistence.Outbox;
using Shopera.Infrastructure.Persistence.Outbox.Handlers;
using Shopera.Infrastructure.Repositories;
using Shopera.Infrastructure.Services;
using Shopera.Domain.Events;

namespace Shopera.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString, IConfiguration? configuration = null)
    {
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

        var outboxOptions = services.AddOptions<OutboxProcessingOptions>();
        if (configuration is not null)
            outboxOptions.Bind(configuration.GetSection(OutboxProcessingOptions.SectionName));

        outboxOptions
            .Validate(options => options.BatchSize is >= 1 and <= 500, "Outbox:BatchSize must be between 1 and 500.")
            .Validate(options => options.PollingIntervalSeconds is >= 1 and <= 300, "Outbox:PollingIntervalSeconds must be between 1 and 300.")
            .Validate(options => options.MaxRetryCount is >= 1 and <= 100, "Outbox:MaxRetryCount must be between 1 and 100.")
            .Validate(options => options.LeaseDurationSeconds is >= 10 and <= 3600, "Outbox:LeaseDurationSeconds must be between 10 and 3600.")
            .Validate(options => options.BaseRetryDelaySeconds >= 1 &&
                                 options.MaxRetryDelaySeconds >= options.BaseRetryDelaySeconds &&
                                 options.MaxRetryDelaySeconds <= 86400,
                "Outbox retry delays are invalid.")
            .ValidateOnStart();

        services.AddHealthChecks()
            .AddCheck<SqlServerReadinessHealthCheck>("sql-server", tags: ["ready"]);

        services.AddSingleton<DomainEventTypeRegistry>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IOutboxMessageProcessor, OutboxMessageProcessor>();
        services.AddHostedService<OutboxBackgroundService>();

        services.AddScoped<IDomainEventHandler<OrderStatusChangedDomainEvent>, OrderStatusChangedLoggingHandler>();
        services.AddScoped<IDomainEventHandler<InvoiceStatusChangedDomainEvent>, InvoiceStatusChangedLoggingHandler>();
        services.AddScoped<IDomainEventHandler<ProductStockChangedDomainEvent>, ProductStockChangedLoggingHandler>();

        services.AddIdentity<DanisaIdentityUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IInvoiceRepository, InvoiceRepository>();

        services.AddScoped<IRegisterService, RegisterService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IJwtService, JwtService>();

        return services;
    }
}
