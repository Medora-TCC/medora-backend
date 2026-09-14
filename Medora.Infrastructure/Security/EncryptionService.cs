using System.Security.Cryptography;
using System.Text;
using Medora.Application.Interfaces.Services.Security;
using Microsoft.Extensions.Configuration;

namespace Medora.Infrastructure.Security;

public class EncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public EncryptionService(IConfiguration configuration)
    {
        var base64Key = configuration["Encryption:Key"]
                        ?? throw new InvalidOperationException(
                            "Chave de criptografia 'Security:EncryptionKey' não configurada.");
        ;
        _key = Convert.FromBase64String(base64Key);

        if (_key.Length != 32)
        {
            throw new ArgumentException("A chave de criptografia deve possuir exatamente 32 bytes.");
        }
    }

    public string Encrypt(string plainText)
    {
        if(String.IsNullOrEmpty(plainText))
            return plainText;
        
        byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] tag = new byte[TagSize];
        byte[] cipherBytes = new byte[plainBytes.Length];

        using (var aesGcm = new AesGcm(_key, TagSize))
        {
            aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);
        }
        
        byte[] combined = new byte[NonceSize + TagSize + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, combined, NonceSize, TagSize);
        Buffer.BlockCopy(cipherBytes, 0, combined, NonceSize + TagSize, cipherBytes.Length);
        
        return Convert.ToBase64String(combined);
    }

    public string Decrypt(string encryptedText)
    {
        if(String.IsNullOrEmpty(encryptedText))
            return encryptedText;
        
        byte[] combined = Convert.FromBase64String(encryptedText);

        if (combined.Length < NonceSize + TagSize)
            throw new CryptographicException("Payload de criptografia inválido ou corrompido.");
        
        byte[] nonce = new byte[NonceSize];
        byte[] tag = new byte[TagSize];
        int cipherBytesLength = combined.Length - NonceSize - TagSize;
        byte[] cipherBytes = new byte[cipherBytesLength];
        byte[] plainBytes = new byte[cipherBytesLength];
        
        Buffer.BlockCopy(combined, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(combined, NonceSize, tag, 0, TagSize);
        Buffer.BlockCopy(combined, NonceSize + TagSize, cipherBytes, 0, cipherBytesLength);
        
        using (var aesGcm = new AesGcm(_key, TagSize))
        {
            aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);
        }
        
        return Encoding.UTF8.GetString(plainBytes);
    }
}