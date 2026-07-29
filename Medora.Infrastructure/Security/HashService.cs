using Medora.Application.Interfaces.Security;
using Sodium;

namespace Medora.Infrastructure.Security;

public class HashService : IHashService
{
    public string HashPassword(string password)
    {
        return PasswordHash.ArgonHashString(password, PasswordHash.StrengthArgon.Moderate);
    }

    public bool VerifyPassword(string password, string hashedPassword)
    {
        return PasswordHash.ArgonHashStringVerify(hashedPassword, password);
    }
}