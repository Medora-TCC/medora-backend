namespace Medora.Application.Interfaces.Services.Security;

public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string encryptedText);
}