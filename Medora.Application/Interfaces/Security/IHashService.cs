namespace Medora.Application.Interfaces.Security;

public interface IHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string hashedPassword, string password);
}