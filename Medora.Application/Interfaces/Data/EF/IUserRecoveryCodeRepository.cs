using Medora.Application.UseCases.RecoveryCodes.Use;
using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface IUserRecoveryCodeRepository
{
    Task Add(UserRecoveryCode recoveryCode);
    Task<bool> UseRecoveryCode(UseRecoveryCodeInput input);
}