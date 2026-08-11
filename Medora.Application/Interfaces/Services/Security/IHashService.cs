namespace Medora.Application.Interfaces.Services.Security;

public interface IHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string hashedPassword, string password);
    string HashString(string? text);
}