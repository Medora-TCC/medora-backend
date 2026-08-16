namespace Medora.Application.Interfaces.Data;

public interface IUnitOfWork
{
    Task<bool> CommitAsync();
    void Attach<TEntity>(TEntity entity) where TEntity : class;

}