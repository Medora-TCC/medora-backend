using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.RecoveryCodes.Use;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class UserRecoveryCodeRepository(AppDbContext context, IUnitOfWork unitOfWork) : IUserRecoveryCodeRepository
{
    public Task Add(UserRecoveryCode recoveryCode)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> UseRecoveryCode(UseRecoveryCodeInput input)
    {
        await context.Set<UserRecoveryCode>()
            .Where(rc => rc.UserId == Guid.Parse(input.UserId) && rc.Code == input.RecoveryCode)
            .ExecuteUpdateAsync(s => s
                .SetProperty(rc => rc.IsUsed, true)
                .SetProperty(rc => rc.UpdatedAt, DateTime.UtcNow));

        return true;
    }
}