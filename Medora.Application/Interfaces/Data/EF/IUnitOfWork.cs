namespace Medora.Application.Interfaces.Data.EF;

public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<bool> CommitAsync();
    Task RollbackAsync(CancellationToken cancellationToken = default);
    void Attach<TEntity>(TEntity entity) where TEntity : class;

}