using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class UserRepository(AppDbContext context) : IUserRepository
{
    public async Task Register(User user)
    {
         await context.AddAsync(user);
    }

    public async Task UpdateTotpSecret(Guid userId, string newSecret, CancellationToken cancellationToken = default)
    {
        await context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setter => setter
                .SetProperty(u => u.TotpSecret, newSecret), cancellationToken);
    }

    public async Task UpdateVerifyEmail(Guid userId, CancellationToken cancellationToken)
    {
        await context.Users.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setter => setter
                .SetProperty(u => u.IsEmailVerified, true), cancellationToken);
     }
     
    public async Task UpdatePassword(Guid userId, string newPassword, CancellationToken cancellationToken = default)
    {
        await context.Users
            .Where(u => u.Id == userId)
            .ExecuteUpdateAsync(setter => setter
                .SetProperty(u => u.HashedPassword, newPassword), cancellationToken);
    }

    public Task<User?> GetById(Guid id) =>
        context.Users.FirstOrDefaultAsync(u => u.Id == id);

}
