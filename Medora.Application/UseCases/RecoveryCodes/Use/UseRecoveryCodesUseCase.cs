using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.RecoveryCodes.Use;

public class UseRecoveryCodesUseCase(
    IUserRecoveryCodeQueries userRecoveryCodeQueries,
    IUserRecoveryCodeRepository userRecoveryCodeRepository
    )
{
    public async Task<UseRecoveryCodeOutput> Use(UseRecoveryCodeInput input)
    {
        if(input.UserId == null) 
            throw new UnauthorizedAccessException();
        
        var isUsed = await userRecoveryCodeQueries.IsRecoveryCodeUsed(input.UserId, input.RecoveryCode);
        
        // TODO: Criar Exception personalizada
        if (isUsed is null)
            throw new ArgumentException();

        if (isUsed == true)
            throw new ArgumentException();

        await userRecoveryCodeRepository.UseRecoveryCode(input);
        
        throw new NotImplementedException();
    } 
}