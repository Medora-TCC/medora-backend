namespace Medora.Domain.Models;

/// <summary>
/// Foto de perfil do usuário (paciente ou médico), guardada no MinIO. Uma por usuário: enviar outra troca
/// a anterior, e apagar remove o arquivo e a linha (direito de eliminação, LGPD art. 18, VI).
/// </summary>
public class ProfilePhoto
{
    // fotos de celular passam fácil de 5 MB; o app já reduz antes de enviar, o limite é para quem manda o original
    public const long MaxSizeBytes = 15 * 1024 * 1024;

    public const string SizeMessage = "A foto precisa ter até 15 MB.";

    public static readonly IReadOnlyList<string> AllowedContentTypes = ["image/jpeg", "image/png"];

    private ProfilePhoto()
    {
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public string Key { get; private set; } = null!;

    public string BucketName { get; private set; } = null!;

    public string ContentType { get; private set; } = null!;

    public long SizeBytes { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static ProfilePhoto Create(Guid userId, string key, string bucketName, string contentType, long sizeBytes)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("O usuário é obrigatório.", nameof(userId));

        var now = DateTime.UtcNow;
        var photo = new ProfilePhoto { UserId = userId, CreatedAt = now };

        photo.Replace(key, bucketName, contentType, sizeBytes);

        return photo;
    }

    public void Replace(string key, string bucketName, string contentType, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("O arquivo da foto é obrigatório.", nameof(key));

        EnsureValid(contentType, sizeBytes);

        Key = key;
        BucketName = bucketName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UpdatedAt = DateTime.UtcNow;
    }

    public static void EnsureValid(string contentType, long sizeBytes)
    {
        if (!AllowedContentTypes.Contains(contentType))
            throw new ArgumentException("A foto precisa ser JPG ou PNG.");

        if (sizeBytes <= 0 || sizeBytes > MaxSizeBytes)
            throw new ArgumentException(SizeMessage);
    }
}
