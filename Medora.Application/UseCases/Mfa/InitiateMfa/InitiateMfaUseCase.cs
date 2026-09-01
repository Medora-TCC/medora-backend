using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public class InitiateMfaUseCase(IUserQueries userQueries, SendVerificationEmailHelper verificationEmailHelper)
{
    public async Task<OutputInitiateMfa> InitiateMfa(string? userId)
    {
        if (userId == null)
            throw new UnauthorizedAccessException();
        
        var useAuthenticationApp =
            await userQueries.VerifyAuthenticationApp(userId) ?? throw new UnauthorizedAccessException();

        if (useAuthenticationApp)
        {
            return new OutputInitiateMfa(true, null);
        }
        
        var email = await userQueries.GetUserEmail(userId);
        
        await verificationEmailHelper.SendAsync(userId, email!, "mfa");

        return new OutputInitiateMfa(false, email);
    }
}