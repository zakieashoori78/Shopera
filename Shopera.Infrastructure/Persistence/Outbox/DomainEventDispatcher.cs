using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Shopera.Application.Interfaces.Events;
using Shopera.Domain.Common;

namespace Shopera.Infrastructure.Persistence.Outbox;

public sealed class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    private static readonly MethodInfo DispatchTypedMethod = typeof(DomainEventDispatcher)
        .GetMethod(nameof(DispatchTypedAsync), BindingFlags.Instance | BindingFlags.NonPublic)!;

    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var method = DispatchTypedMethod.MakeGenericMethod(domainEvent.GetType());
        var task = (Task)method.Invoke(this, [domainEvent, cancellationToken])!;
        await task.ConfigureAwait(false);
    }

    private async Task DispatchTypedAsync<TDomainEvent>(
        TDomainEvent domainEvent,
        CancellationToken cancellationToken)
        where TDomainEvent : IDomainEvent
    {
        var handlers = serviceProvider.GetServices<IDomainEventHandler<TDomainEvent>>().ToArray();
        if (handlers.Length == 0)
        {
            throw new InvalidOperationException(
                $"No domain event handlers are registered for '{typeof(TDomainEvent).FullName}'.");
        }

        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await handler.HandleAsync(domainEvent, cancellationToken).ConfigureAwait(false);
        }
    }
}
