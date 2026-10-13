using System.Security.Cryptography;
using Medora.Application.Interfaces.Services.Security;

namespace Medora.Infrastructure.Security;

/// <summary>
/// Gera o <c>_secretCode</c> da especificação SBIS/ITI. Omite O, 0, I e 1: o
/// paciente informa esse código de viva-voz ou digitando a partir de um aviso.
/// </summary>
public class SecretCodeGenerator : ISecretCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int Length = 8;

    public string Generate() =>
        string.Create(Length, 0, (span, _) =>
        {
            for (var i = 0; i < span.Length; i++)
                span[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        });
}
