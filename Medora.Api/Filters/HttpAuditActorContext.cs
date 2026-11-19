using Medora.Application.Interfaces.Services.Audit;

namespace Medora.Api.Filters;

public class HttpAuditActorContext(IHttpContextAccessor httpContextAccessor) : IAuditActorContext
{
    public void SetActor(Guid userId)
    {
        if (httpContextAccessor.HttpContext is { } context)
            context.Items[AuditItemKeys.UserId] = userId;
    }
}