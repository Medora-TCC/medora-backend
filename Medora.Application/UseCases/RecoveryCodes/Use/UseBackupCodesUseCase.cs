using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.RecoveryCodes.Use;

public class UseBackupCodesUseCase(
    IUserBackupCodeQueries userBackupCodeQueries,
    IUserQueries userQueries,
    IUserBackupCodeRepository userBackupCodeRepository,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService
    )
{
    public async Task<UseBackupCodeOutput> Use(UseBackupCodeInput input)
    {
        if(input.UserId == null) 
            throw new UnauthorizedAccessException();
        
        var isUsed = await userBackupCodeQueries.IsBackupCodeUsed(input.UserId, input.BackupCode);
        
        // TODO: Criar Exception personalizada
        if (isUsed is null || isUsed == true)
            throw new ArgumentException();

        await userBackupCodeRepository.UseBackupCode(input);
        
        var role = await userQueries.GetUserRole(input.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(input.UserId, role!.RoleName);
        var refreshToken = await refreshTokenService.CreateAsync(input.UserId);

        return new UseBackupCodeOutput(accessToken, refreshToken);
    } 
}