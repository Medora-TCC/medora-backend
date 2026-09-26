using Medora.Application.Common.Extensions;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Auth.ResetPassword;

public class ResetPasswordUseCase(
    IUserQueries userQueries,
    IRedisService redisService,
    IHashService hashService,
    IUserRepository userRepository,
    IRefreshTokenService refreshTokenService,
    ITrustedDeviceService trustedDeviceService
)
{
    public async Task Reset(ResetPasswordInput input)
    {
        var credentials = await userQueries.GetUserCredentials(input.Email) ?? throw new MfaValidationFailureException();

        var key = $"{MfaAction.ResetPassword.ToValue()}:{credentials.Id}";
        
        var value = await redisService.GetAsync(key) ?? throw new MfaValidationFailureException();

        if (value != input.Code)
            throw new MfaIncorrectTokenException();
        
        // TODO: validar senha
        var hashedNewPassword = hashService.HashPassword(input.Password);

        await userRepository.UpdatePassword(Guid.Parse(credentials.Id), hashedNewPassword);
        
        await redisService.KeyDeleteAsync(key);
        
        await refreshTokenService.RevokeAllAsync(credentials.Id);
        
        await trustedDeviceService.RevokeAllAsync(credentials.Id);
    }
}