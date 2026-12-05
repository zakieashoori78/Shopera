using System.Text.Json;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shopera.Domain.Common;
using Shopera.Domain.Entities;
using Shopera.Infrastructure.Identity;
using Shopera.Infrastructure.Persistence.Outbox;

namespace Shopera.Infrastructure.Persistence;

public sealed class ApplicationDbContext : IdentityDbContext<DanisaIdentityUser>
{
    private static readonly JsonSerializerOptions OutboxJsonOptions = new(JsonSerializerDefaults.Web);
    private readonly List<(Entity<int> Entity, IDomainEvent Event)> _transactionStagedEvents = [];
    private readonly List<OutboxMessage> _transactionStagedMessages = [];

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductDetail> ProductDetails => Set<ProductDetail>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceDetail> InvoiceDetails => Set<InvoiceDetail>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override int SaveChanges() => SaveChanges(acceptAllChangesOnSuccess: true);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var captured = CaptureNewDomainEvents();
        try
        {
            var result = base.SaveChanges(acceptAllChangesOnSuccess);
            CompleteSuccessfulSave(captured);
            return result;
        }
        catch
        {
            RemoveCapturedOutboxMessages(captured.OutboxMessages);
            throw;
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

    public override async Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        var captured = CaptureNewDomainEvents();
        try
        {
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            CompleteSuccessfulSave(captured);
            return result;
        }
        catch
        {
            RemoveCapturedOutboxMessages(captured.OutboxMessages);
            throw;
        }
    }

    /// <summary>Called by the Unit of Work only after the owning DB transaction commits.</summary>
    internal void CompleteDomainEventTransaction()
    {
        RemoveStagedEventsFromAggregates();
        _transactionStagedEvents.Clear();
        _transactionStagedMessages.Clear();
    }

    /// <summary>
    /// Called after rollback/disposal. Keep aggregate events for diagnostics/retry
    /// and detach outbox rows whose inserts were rolled back with the transaction.
    /// The failed request scope should then be disposed rather than reused.
    /// </summary>
    internal void AbandonDomainEventTransaction()
    {
        foreach (var message in _transactionStagedMessages)
            Entry(message).State = EntityState.Detached;

        _transactionStagedEvents.Clear();
        _transactionStagedMessages.Clear();
    }

    private CapturedDomainEvents CaptureNewDomainEvents()
    {
        var alreadyStaged = new HashSet<IDomainEvent>(
            _transactionStagedEvents.Select(item => item.Event),
            ReferenceEqualityComparer.Instance);

        var events = ChangeTracker.Entries()
            .Select(entry => entry.Entity)
            .OfType<Entity<int>>()
            .Distinct()
            .SelectMany(entity => entity.DomainEvents
                .Where(domainEvent => !alreadyStaged.Contains(domainEvent))
                .Select(domainEvent => (Entity: entity, Event: domainEvent)))
            .ToArray();

        var messages = events.Select(item =>
        {
            var eventType = item.Event.GetType();
            var payload = JsonSerializer.Serialize(item.Event, eventType, OutboxJsonOptions);
            return OutboxMessage.Create(
                eventType.FullName ?? eventType.Name,
                payload,
                item.Event.OccurredOnUtc);
        }).ToArray();

        if (messages.Length > 0)
            OutboxMessages.AddRange(messages);

        return new CapturedDomainEvents(events, messages);
    }

    private void CompleteSuccessfulSave(CapturedDomainEvents captured)
    {
        if (Database.CurrentTransaction is not null)
        {
            // Do not clear events until the outer transaction commits. This also
            // prevents duplicate outbox rows when SaveChanges is called twice
            // inside one transaction (as in checkout).
            _transactionStagedEvents.AddRange(captured.Events);
            _transactionStagedMessages.AddRange(captured.OutboxMessages);
            return;
        }

        RemoveEventsFromAggregates(captured.Events);
    }

    private void RemoveStagedEventsFromAggregates() =>
        RemoveEventsFromAggregates(_transactionStagedEvents);

    private static void RemoveEventsFromAggregates(
        IEnumerable<(Entity<int> Entity, IDomainEvent Event)> events)
    {
        foreach (var group in events.GroupBy(item => item.Entity))
            group.Key.RemoveDomainEvents(group.Select(item => item.Event));
    }

    private void RemoveCapturedOutboxMessages(IEnumerable<OutboxMessage> messages)
    {
        foreach (var message in messages)
            Entry(message).State = EntityState.Detached;
    }

    private sealed record CapturedDomainEvents(
        (Entity<int> Entity, IDomainEvent Event)[] Events,
        OutboxMessage[] OutboxMessages);
}
