using Medora.Application.Interfaces.Data.EF;
using Microsoft.EntityFrameworkCore.Storage;

namespace Medora.Infrastructure.Data.EF;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private IDbContextTransaction? _currentTransaction;

    void IUnitOfWork.Attach<TEntity>(TEntity entity) where TEntity : class
    {
        context.Attach(entity);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null) throw new InvalidOperationException("Uma transação já está em andamento.");

        _currentTransaction = await context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task<bool> CommitAsync()
    {
        var success = await context.SaveChangesAsync() > 0;

        if (_currentTransaction != null)
            try
            {
                await _currentTransaction.CommitAsync();
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }

        return success;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_currentTransaction != null) await _currentTransaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }
}