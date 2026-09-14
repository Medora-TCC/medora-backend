using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Medora.Infrastructure.Data.Tables;
using Npgsql;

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
        bool success;

        try
        {
            success = await context.SaveChangesAsync() > 0;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                                                  {
                                                      SqlState: PostgresErrorCodes.UniqueViolation,
                                                      ConstraintName: AppointmentConfiguration.UniqueActiveSlotIndex
                                                  })
        {
            throw new ConflictException("Esse horário acabou de ser preenchido. Escolha outro.");
        }

        if (_currentTransaction != null)
        {
            try
            {
                await _currentTransaction.CommitAsync();
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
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