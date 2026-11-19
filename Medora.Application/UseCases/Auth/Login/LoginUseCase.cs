using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Audit;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Application.UseCases.Auth.Login;

public class LoginUseCase(
    IJwtService jwtService,
    IRefreshTokenService refreshTokenService,
    IHashService hashService,
    IUserQueries userQueries,
    ITrustedDeviceService trustedDeviceService,
    IAuditActorContext auditActor)
{
    public async Task<LoginOutput>Login(LoginInput input)
    {
        var credentials = await userQueries.GetUserCredentials(input.Email) ?? throw new UnauthorizedAccessException();

        auditActor.SetActor(Guid.Parse(credentials.Id));

        if (!hashService.VerifyPassword(credentials.HashedPassword, input.Password))
            throw new UnauthorizedAccessException();
        
        if (!credentials.IsActive)
            throw new UnauthorizedAccessException();

        if (!await trustedDeviceService.VerifyTrustedDeviceAsync(credentials.Id, input.DeviceId))
        {
            var mfaToken = jwtService.GenerateMfaIntermediateToken(credentials.Id, input.Email);

            throw new MfaRequiredException(mfaToken, true);
        }

        var role = await userQueries.GetUserRole(credentials.Id);
        
        if (role == null) 
            throw new UnauthorizedAccessException();

        var accessToken = jwtService.GenerateAccessToken(credentials.Id, role.RoleName);
        var refreshToken = await refreshTokenService.CreateAsync(credentials.Id);

        return new LoginOutput(accessToken, refreshToken); 
    }
}