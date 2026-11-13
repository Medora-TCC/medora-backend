namespace Medora.Domain.Models;

/// <summary>
/// Celular que aceitou receber notificações push (token do Expo). Sai ao fazer logout ou quando o Expo
/// avisa que o app foi desinstalado, para não guardar identificador de aparelho sem uso (LGPD art. 15).
/// </summary>
public class PushDevice
{
    public const int MaxTokenLength = 200;

    private PushDevice()
    {
    }

    public long Id { get; private set; }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public string Token { get; private set; } = null!;

    public string Platform { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime LastSeenAt { get; private set; }

    public static PushDevice Register(Guid userId, string token, string platform)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("O usuário é obrigatório.", nameof(userId));

        var now = DateTime.UtcNow;
        var device = new PushDevice { CreatedAt = now };

        device.MoveTo(userId, token, platform);

        return device;
    }

    /// <summary>
    /// O mesmo celular pode trocar de conta: o token passa a ser do usuário que entrou por último.
    /// </summary>
    public void MoveTo(Guid userId, string token, string platform)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
            throw new ArgumentException("Token de notificação inválido.", nameof(token));

        if (platform is not ("android" or "ios"))
            throw new ArgumentException("Plataforma inválida.", nameof(platform));

        UserId = userId;
        Token = token.Trim();
        Platform = platform;
        LastSeenAt = DateTime.UtcNow;
    }
}
