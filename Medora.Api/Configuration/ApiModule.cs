using FluentValidation;
using Medora.Api.Filters;
using Medora.Application.Interfaces.Services.Audit;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Doctors.Register;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Security.Claims;
using System.Text;

namespace Medora.Api.Configuration;

public static class ApiModule
{
    public static void AddApiServices(this IServiceCollection services, IConfiguration config)
    {
        services.AddValidatorsFromAssemblyContaining<DoctorRegistrationValidator>();
        services.AddScoped<IAuditActorContext, HttpAuditActorContext>();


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
                            return Task.CompletedTask;
                        }

                        if (string.IsNullOrEmpty(context.Request.Headers.Authorization)
                            && context.Request.Cookies.ContainsKey("mfa_token"))
                        {
                            context.Token = context.Request.Cookies["mfa_token"];
                        }
                        return Task.CompletedTask;
                    },

                    OnTokenValidated = async context =>
                    {
                        var userIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!Guid.TryParse(userIdClaim, out var userId))
                            return;

                        var store = context.HttpContext.RequestServices.GetRequiredService<ISessionRevocationStore>();
                        var revokedBefore = await store.GetRevokedBeforeAsync(userId);

                        if (revokedBefore is not null && context.SecurityToken.ValidFrom < revokedBefore.Value.UtcDateTime)
                            context.Fail("Sessão encerrada.");
                    },
                };
            });
    }
}