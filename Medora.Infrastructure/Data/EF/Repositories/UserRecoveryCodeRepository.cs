using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.RecoveryCodes.Use;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class UserBackupCodeRepository(AppDbContext context, IUnitOfWork unitOfWork) : IUserBackupCodeRepository
{
    public Task Add(UserBackupCodes backupCodes)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> UseBackupCode(UseBackupCodeInput input)
    {
        await context.Set<UserBackupCodes>()
            .Where(rc => rc.UserId == Guid.Parse(input.UserId) && rc.Code == input.BackupCode)
            .ExecuteUpdateAsync(s => s
                .SetProperty(rc => rc.IsUsed, true)
                .SetProperty(rc => rc.UpdatedAt, DateTime.UtcNow));

        return true;
    }
}