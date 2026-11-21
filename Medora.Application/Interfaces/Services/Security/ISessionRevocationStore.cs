using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Services.Security;

public interface ISessionRevocationStore
{
    Task RevokeAllAsync(Guid userId);
    Task<DateTimeOffset?> GetRevokedBeforeAsync(Guid userId);
}