using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Services.Audit;

public interface IAuditActorContext
{
    void SetActor(Guid userId);
}