namespace Medora.Api.Extensions;
using Microsoft.AspNetCore.Http;

public static class CookiesExtensions
{
    public static void WriteMfaTokenCookie(this HttpResponse response, string token)
    {
        response.Cookies.Append("mfa_token", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.UtcNow.AddMinutes(15)
        });
    }
    
    public static void DeleteMfaIntermediateTokenCookie(this HttpResponse response)
    {
        // Sem Secure/SameSite=None o navegador ignora o apagar, porque o cookie foi criado com essas opções
        response.Cookies.Delete("mfa_token", CrossSiteCookie());
    }
    
    public static void WriteTrustedDeviceCookie(this HttpResponse response, string? token)
    {
        if (token is null)
            return;

        response.Cookies.Append("trusted-device-id", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None
        });
    }
    
    public static void WriteRefreshTokenCookie(this HttpResponse response, string tokenId, int expirationHours)
    {
        response.Cookies.Append("refresh-token", tokenId, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Expires = DateTimeOffset.UtcNow.AddHours(expirationHours)
        });
    }
    
    public static void DeleteRefreshTokenCookie(this HttpResponse response)
    {
        response.Cookies.Delete("refresh-token", CrossSiteCookie());
    }

    private static CookieOptions CrossSiteCookie() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.None
    };
}