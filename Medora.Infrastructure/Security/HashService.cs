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
}