using Medora.Application.Interfaces.Services.Audit;

namespace Medora.Infrastructure.Audit;

public sealed class NoOpAuditActorContext : IAuditActorContext
{
    public void SetActor(Guid userId)
    {
    }
}