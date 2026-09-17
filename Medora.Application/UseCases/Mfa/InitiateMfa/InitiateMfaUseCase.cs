using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Services.Communication;

namespace Medora.Application.UseCases.Mfa.InitiateMfa;

public class InitiateMfaUseCase(IUserQueries userQueries, IEmailDispatcherService emailDispatcherService)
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
        
        await emailDispatcherService.SendVerificationEmailAsync(userId, email!, "mfa");

        return new OutputInitiateMfa(false, email);
    }
}