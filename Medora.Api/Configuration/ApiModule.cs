using FluentValidation;
using Medora.Application.UseCases.Doctors.Register;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Medora.Api.Configuration;

public static class ApiModule
{
    public static void AddApiServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatorsFromAssemblyContaining<DoctorRegistrationValidator>();

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                var secret = config["Jwt:Secret"] ?? throw new InvalidOperationException("Jwt secret não configurado.");
                var validIssuer = config["Jwt:Issuer"] ??
                                  throw new InvalidOperationException("Jwt issuer não configurado.");
                var validAudience = config["Jwt:Audience"] ??
                                    throw new InvalidOperationException("Jwt audience não configurado.");

                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = validIssuer,
                    ValidAudience = validAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret))
                };
                
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(accessToken) &&
                            context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                        {
                            context.Token = accessToken;
                            return Task.CompletedTask; // token não pode ser sobrescrito pelo que vem dos cookies - class
                        }
                        
                        if (string.IsNullOrEmpty(context.Request.Headers.Authorization)
                            && context.Request.Cookies.ContainsKey("mfa_token"))
                        {
                            context.Token = context.Request.Cookies["mfa_token"];
                        }
                        return Task.CompletedTask;
                    }
                };
            });
    }
}