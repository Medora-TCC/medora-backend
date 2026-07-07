namespace Medora.Application.Interfaces.Data;

public interface IUnitOfWork
{
    Task<bool> CommitAsync();
}