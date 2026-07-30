using System.Reflection;
using FluentValidation;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Application.Configuration;

public static class ApplicationModule
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddAutoMapper(config => { },Assembly.GetExecutingAssembly());
        
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        
        // UseCases
        
        // Login
        services.AddScoped<LoginUseCase>();
        //Refresh
        services.AddScoped<RefreshTokenUseCase>();
        //Logout
        services.AddScoped<LogoutUseCase>();
    }
}