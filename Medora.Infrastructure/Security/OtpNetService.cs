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
}