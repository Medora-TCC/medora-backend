using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.RecoveryCodes.Use;

public class UseBackupCodesUseCase(
    IUserBackupCodeQueries userBackupCodeQueries,
    IUserBackupCodeRepository userBackupCodeRepository
    )
{
    public async Task<UseBackupCodeOutput> Use(UseBackupCodeInput input)
    {
        if(input.UserId == null) 
            throw new UnauthorizedAccessException();
        
        var isUsed = await userBackupCodeQueries.IsBackupCodeUsed(input.UserId, input.BackupCode);
        
        // TODO: Criar Exception personalizada
        if (isUsed is null)
            throw new ArgumentException();

        if (isUsed == true)
            throw new ArgumentException();

        await userBackupCodeRepository.UseBackupCode(input);
        
        throw new NotImplementedException();
    } 
}