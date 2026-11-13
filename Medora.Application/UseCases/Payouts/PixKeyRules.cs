using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Validates a Pix key and masks it for display. Only random and CNPJ keys are accepted because
/// they expose less personal data than CPF, e-mail or phone keys (LGPD data minimization).
/// </summary>
public static class PixKeyRules
{
    private const int VisibleCharacters = 4;

    /// <summary>
    /// Normalizes a Pix key.
    /// </summary>
    /// <param name="type">The key type.</param>
    /// <param name="key">The key as typed by the doctor.</param>
    /// <exception cref="ArgumentException">The key is not valid for the type.</exception>
    public static string Normalize(PixKeyType type, string? key)
    {
        var value = key?.Trim() ?? string.Empty;
        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());

        return type switch
        {
            PixKeyType.Cnpj when IsValidCnpj(digits) => digits,
            PixKeyType.Random when Guid.TryParseExact(value, "D", out var random) => random.ToString(),
            _ => throw new ArgumentException("Chave Pix inválida para o tipo escolhido.", nameof(key))
        };
    }

    /// <summary>
    /// Hides the middle of a Pix key, the only form of the key that leaves the API.
    /// </summary>
    /// <param name="key">The normalized key.</param>
    public static string Mask(string key) => $"{key[..VisibleCharacters]}****{key[^VisibleCharacters..]}";

    private static bool IsValidCnpj(string digits) =>
        digits.Length == 14
        && digits.Distinct().Count() > 1
        && digits[12] - '0' == CheckDigit(digits[..12], [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2])
        && digits[13] - '0' == CheckDigit(digits[..13], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;

        return remainder < 2 ? 0 : 11 - remainder;
    }
}
