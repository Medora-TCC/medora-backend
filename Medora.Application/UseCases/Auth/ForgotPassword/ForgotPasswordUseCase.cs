using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Auth.ForgotPassword;

public class ForgotPasswordUseCase(
    IUserQueries userQueries,
    IEmailDispatcherService emailDispatcherService
)
{
    public async Task Init(ForgotPasswordInput input)
    {
        var credentials = await userQueries.GetUserCredentials(input.Email);

        if (credentials is not null)
        {
            await emailDispatcherService.SendVerificationEmailAsync(credentials.Id, credentials.Email, MfaAction.ResetPassword);
        }
    }
}