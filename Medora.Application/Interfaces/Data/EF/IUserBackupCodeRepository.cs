using Medora.Application.UseCases.RecoveryCodes.Use;
using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IUserBackupCodeRepository
{
    Task Add(UserBackupCodes backupCodes);
    Task<bool> UseBackupCode(UseBackupCodeInput input);
}