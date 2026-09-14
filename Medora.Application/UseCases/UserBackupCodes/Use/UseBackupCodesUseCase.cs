using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.UserBackupCodes.Use;

public class UseBackupCodesUseCase(
    IUserBackupCodeQueries userBackupCodeQueries,
    IUserQueries userQueries,
    IUserBackupCodeRepository userBackupCodeRepository,
    IHashService hashService,
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService
    )
{
    public async Task<UseBackupCodeOutput> Use(UseBackupCodeInput input)
    {
        if(input.UserId == null) 
            throw new UnauthorizedAccessException();
        
        var hashedBackupCode = hashService.HashString(input.BackupCode);
        
        var isUsed = await userBackupCodeQueries.IsBackupCodeUsed(input.UserId, hashedBackupCode);
        
        // TODO: Criar Exception personalizada
        if (isUsed is null || isUsed == true)
            throw new ArgumentException();

        await userBackupCodeRepository.UseBackupCode(input.UserId, hashedBackupCode);
        
        var role = await userQueries.GetUserRole(input.UserId);
        
        var accessToken = jwtService.GenerateAccessToken(input.UserId, role!.RoleName);
        var refreshToken = await refreshTokenService.CreateAsync(input.UserId);

        return new UseBackupCodeOutput(accessToken, refreshToken);
    } 
}