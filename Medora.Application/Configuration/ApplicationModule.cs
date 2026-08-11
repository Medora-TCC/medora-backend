using System.Reflection;
using FluentValidation;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Medora.Application.UseCases.Communications;
using Medora.Application.UseCases.Mfa.InitiateMfa;
using Medora.Application.UseCases.Mfa.VerifyMfa;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Application.Configuration;

public static class ApplicationModule
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddAutoMapper(config => { },Assembly.GetExecutingAssembly());
        
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        
        // UseCases
        
        // Auth
        services.AddScoped<LoginUseCase>();
        services.AddScoped<RefreshUseCase>();
        services.AddScoped<LogoutUseCase>();
        
        // Mfa
        services.AddScoped<InitiateMfaUseCase>();
        services.AddScoped<VerifyMfaUseCase>();
        
        // Communications
        services.AddScoped<SendEmailUseCase>();
    }
}