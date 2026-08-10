using System.Security.Cryptography;
using System.Text;
using Medora.Application.Interfaces.Services.Security;
using Sodium;

namespace Medora.Infrastructure.Security;

public class HashService : IHashService
{
    public string HashPassword(string password)
    {
        return PasswordHash.ArgonHashString(password, PasswordHash.StrengthArgon.Moderate);
    }

    public bool VerifyPassword(string hashedPassword, string password)
    {
        return PasswordHash.ArgonHashStringVerify(hashedPassword, password);
    }

    public string HashString(string? text)
    {

        if (text is null)
        {
            return string.Empty;
        }
        using var sha256Hash = SHA256.Create();
        
        var bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(text));

        return Convert.ToHexString(bytes).ToLower();
    }
}