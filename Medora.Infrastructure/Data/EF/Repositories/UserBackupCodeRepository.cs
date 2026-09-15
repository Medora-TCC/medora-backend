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
        // ana: revisar — por quê o bool agora vem do ExecuteUpdateAsync e não do commit?
        // CommitAsync deixou de devolver contagem de linhas (ver IUnitOfWork). Mas
        // ExecuteUpdateAsync não passa pelo change tracker: ele já gravou no banco e
        // devolve as linhas afetadas — é ELE quem sabe se o código existia. O
        // SaveChangesAsync seguinte não tem nada sujo para gravar e devolveria 0, ou
        // seja, o `> 0` anterior respondia false mesmo quando o código era válido.
        var afetadas = await context.Set<UserBackupCodes>()
            .Where(rc => rc.UserId == Guid.Parse(userId) && rc.Code == backupCode)
            .ExecuteUpdateAsync(s => s
                .SetProperty(rc => rc.IsUsed, true)
                .SetProperty(rc => rc.UpdatedAt, DateTime.UtcNow));

        await unitOfWork.CommitAsync();

        return afetadas > 0;
    }
}