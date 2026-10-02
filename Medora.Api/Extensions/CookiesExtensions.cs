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
        response.Cookies.Delete("mfa_token");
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
        response.Cookies.Delete("refresh-token");
    }
    
}