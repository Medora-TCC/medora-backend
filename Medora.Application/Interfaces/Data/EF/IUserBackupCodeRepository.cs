using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IUserBackupCodeRepository
{
    Task AddRangeAsync(List<UserBackupCodes> backupCodes);
    Task<bool> UseBackupCode(string userId, string backupCode);
}