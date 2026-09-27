using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Enums;
using System.Text.RegularExpressions;

namespace Medora.Application.UseCases.Mfa.ResendEmail;

public partial class ResendEmailUseCase(
    IUserQueries userQueries,
    IEmailDispatcherService SendEmail)
{
    public async Task Excute(string identifier)
    {
        string userId;
        string email;

        if (IsEmail(identifier))
        {
            email = identifier;
            userId = await userQueries.GetUserIdByEmail(identifier)
                ?? throw new ArgumentException("Erro ao pegar o usuario, por favor contate o suporte");
        }
        else
        {
            userId = identifier;
            email = await userQueries.GetUserEmail(identifier)
                ?? throw new ArgumentException("Erro ao pegar o email do usuario, por favor contate o suporte");
        }

        await SendEmail.SendVerificationEmailAsync(userId, email, MfaAction.EmailVerification);
    }

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailRegexGenerated();

    private static bool IsEmail(string value) => EmailRegexGenerated().IsMatch(value);
}