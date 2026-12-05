using System.Data;
using Microsoft.EntityFrameworkCore;
using Shopera.Application.Common;
using Microsoft.EntityFrameworkCore.Storage;
using Shopera.Application.Interfaces.Persistence;

namespace Shopera.Infrastructure.Persistence;

public sealed class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyException(
                "The resource was changed by another request. Refresh it and try again.",
                exception);
        }
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default, IsolationLevel isolationLevel = IsolationLevel.ReadCommitted)
    {
        var transaction = await context.Database.BeginTransactionAsync(isolationLevel, cancellationToken);
        return new EfUnitOfWorkTransaction(context, transaction);
    }

    private sealed class EfUnitOfWorkTransaction(
        ApplicationDbContext context,
        IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        private bool _completed;

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            if (_completed)
                throw new InvalidOperationException("The transaction has already been completed.");

            try
            {
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                finally
                {
                    context.AbandonDomainEventTransaction();
                    _completed = true;
                }

                throw;
            }

            _completed = true;
            context.CompleteDomainEventTransaction();
        }

        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            if (_completed)
                return;

            try
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            finally
            {
                context.AbandonDomainEventTransaction();
                _completed = true;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                if (!_completed)
                {
                    try
                    {
                        await transaction.RollbackAsync(CancellationToken.None);
                    }
                    finally
                    {
                        context.AbandonDomainEventTransaction();
                        _completed = true;
                    }
                }
            }
            finally
            {
                await transaction.DisposeAsync();
            }
        }
    }
}
