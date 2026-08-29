using System.Security.Cryptography;
using Medora.Application.Interfaces.Services.Security;
using OtpNet;

namespace Medora.Infrastructure.Security;

public class OtpNetService : IOtpService
{
    public bool VerifyMfaCode(string secretKey, string code)
    {
        var secretBytes = Base32Encoding.ToBytes(secretKey);
        var totp = new Totp(secretBytes);
        
        return totp.VerifyTotp(code, out _, VerificationWindow.RfcSpecifiedNetworkDelay);
    }

    public (string Base32Secret, string RawSecret) GenerateTotpSecretKey()
    {
        byte[] secretBytes = RandomNumberGenerator.GetBytes(32);
        
        string base32Secret = Base32Encoding.ToString(secretBytes);
        
        string rawSecret = Convert.ToBase64String(secretBytes);
        
        return (base32Secret, rawSecret);
    }
}