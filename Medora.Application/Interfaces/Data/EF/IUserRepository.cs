using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.EF;

public interface IUserRepository
{
    Task Register(User user);
    Task UpdateTotpSecret(Guid userId, string newSecret, CancellationToken cancellationToken = default);
    Task UpdateVerifyEmail(Guid userId, CancellationToken cancellationToken);
    Task UpdatePassword(Guid userId, string newPassword, CancellationToken cancellationToken = default);

    Task<User?> GetById(Guid id);
}
