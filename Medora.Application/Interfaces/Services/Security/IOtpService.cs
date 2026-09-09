namespace Medora.Application.Interfaces.Services.Security;

public interface IOtpService
{
    bool VerifyMfaCode(string secretKey, string code);
    (string Base32Secret, string RawSecret) GenerateTotpSecretKey();
}