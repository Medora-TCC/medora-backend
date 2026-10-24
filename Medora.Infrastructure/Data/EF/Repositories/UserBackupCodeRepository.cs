using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class UserBackupCodeRepository(AppDbContext context, IUnitOfWork unitOfWork) : IUserBackupCodeRepository
{
    public async Task AddRangeAsync(List<UserBackupCodes> backupCodes)
    {
        await context.Set<UserBackupCodes>().AddRangeAsync(backupCodes);
        await unitOfWork.CommitAsync();
    }

    public async Task<bool> UseBackupCode(string userId, string backupCode)
    {
        var afetadas = await context.Set<UserBackupCodes>()
            .Where(rc => rc.UserId == Guid.Parse(userId) && rc.Code == backupCode)
            .ExecuteUpdateAsync(s => s
                .SetProperty(rc => rc.IsUsed, true)
                .SetProperty(rc => rc.UpdatedAt, DateTime.UtcNow));

        await unitOfWork.CommitAsync();

        return afetadas > 0;
    }
}