using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IPushDeviceRepository
{
    Task<PushDevice?> GetByToken(string token);

    Task Add(PushDevice device);

    Task RemoveToken(Guid userId, string token);

    Task RemoveTokens(IReadOnlyCollection<string> tokens);

    Task<List<PushDevice>> ListByUsers(IReadOnlyCollection<Guid> userIds);
}
