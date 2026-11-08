using System.Text.RegularExpressions;
using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class DocumentSignature : IAuditable, ISoftDeletable
{
    public const int MaxAttempts = 5;

    private static readonly Regex Sha256Hex = new(@"\A[0-9a-f]{64}\z", RegexOptions.Compiled);

    public long Id { get; private set; }

    public long? MedicalRecordId { get; private set; }

    public MedicalRecord? MedicalRecord { get; private set; }

    public long? PrescriptionId { get; private set; }

    public Prescription? Prescription { get; private set; }

    public SignatureStatus Status { get; private set; } = SignatureStatus.NotApplicable;

    public SignatureType SignatureType { get; private set; } = SignatureType.None;

    public string BucketName { get; private set; } = string.Empty;

    public string UnsignedObjectKey { get; private set; } = string.Empty;

    public string UnsignedHash { get; private set; } = string.Empty;

    public string? SignedObjectKey { get; private set; }

    public string? SignedHash { get; private set; }

    public string? ExternalEnvelopeId { get; private set; }

    public string IdempotencyKey { get; private set; } = string.Empty;

    public int AttemptCount { get; private set; }

    public DateTimeOffset? LastAttemptAt { get; private set; }

    public string? LastError { get; private set; }

    public DateTimeOffset? FrozenAt { get; private set; }

    /// <summary>Quando o documento entrou na fila de assinatura (na criação, no modo automático; na autorização, no manual).</summary>
    public DateTimeOffset? QueuedAt { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public DateTimeOffset? SignedAt { get; private set; }

    /// <summary>
    /// O que o certificado de fato afirmou sobre o signatário, extraído do PDF já assinado.
    /// </summary>
    public string? AssertedSignerAttributesJson { get; private set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public DocumentCategory DocumentKind =>
        PrescriptionId is not null || Prescription is not null
            ? DocumentCategory.Prescription
            : MedicalRecordId is not null || MedicalRecord is not null
                ? DocumentCategory.MedicalRecord
                : throw new InvalidOperationException("A assinatura não está vinculada a nenhum documento clínico.");

    public bool CanReplaceFrozenDocument =>
        Status == SignatureStatus.AwaitingDoctor ||
        (Status == SignatureStatus.Failed && ExternalEnvelopeId is null);

    private DocumentSignature() { }

    public static DocumentSignature ForMedicalRecord(long medicalRecordId, string bucketName, string unsignedObjectKey, string unsignedHash, SigningMode mode = SigningMode.Automatic)
    {
        var signature = Create(bucketName, unsignedObjectKey, unsignedHash, mode, DocumentCategory.MedicalRecord);
        signature.MedicalRecordId = medicalRecordId;
        return signature;
    }

    public static DocumentSignature ForPrescription(long prescriptionId, string bucketName, string unsignedObjectKey, string unsignedHash, SigningMode mode = SigningMode.Automatic)
    {
        var signature = Create(bucketName, unsignedObjectKey, unsignedHash, mode, DocumentCategory.Prescription);
        signature.PrescriptionId = prescriptionId;
        return signature;
    }

    public static DocumentSignature ForPrescription(Prescription prescription, string bucketName, string unsignedObjectKey, string unsignedHash, SigningMode mode = SigningMode.Automatic)
    {
        var signature = Create(bucketName, unsignedObjectKey, unsignedHash, mode, DocumentCategory.Prescription);
        signature.Prescription = prescription;
        return signature;
    }

    private static DocumentSignature Create(
        string bucketName, string unsignedObjectKey, string unsignedHash, SigningMode mode, DocumentCategory category)
    {
        if (string.IsNullOrWhiteSpace(bucketName))
            throw new ArgumentException("O nome do bucket não pode ser vazio.", nameof(bucketName));

        if (string.IsNullOrWhiteSpace(unsignedObjectKey))
            throw new ArgumentException("A chave do objeto não pode ser vazia.", nameof(unsignedObjectKey));

        EnsureIsSha256Hex(unsignedHash, nameof(unsignedHash));

        var now = DateTimeOffset.UtcNow;
        var manual = mode == SigningMode.Manual;

        return new DocumentSignature
        {
            BucketName = bucketName.Trim(),
            UnsignedObjectKey = unsignedObjectKey.Trim(),
            UnsignedHash = unsignedHash,
            Status = manual ? SignatureStatus.AwaitingDoctor : SignatureStatus.Pending,
            FrozenAt = now,
            QueuedAt = manual ? null : now,
            IdempotencyKey = $"{DocumentCategorySlug.For(category)}:{Guid.NewGuid():N}"
        };
    }

    private static void EnsureIsSha256Hex(string hash, string paramName)
    {
        if (!Sha256Hex.IsMatch(hash ?? string.Empty))
            throw new ArgumentException(
                "O resumo deve ser um SHA-256 em hexadecimal minúsculo de 64 caracteres.", paramName);
    }

    public void MarkSubmitted(string externalEnvelopeId)
    {
        if (string.IsNullOrWhiteSpace(externalEnvelopeId))
            throw new ArgumentException("O identificador do envelope não pode ser vazio.", nameof(externalEnvelopeId));

        // Reentrância tolerada: o worker pode reprocessar a mesma mensagem.
        if (Status == SignatureStatus.Submitted)
        {
            if (ExternalEnvelopeId == externalEnvelopeId)
                return;

            throw new InvalidOperationException($"A assinatura já está submetida sob o envelope {ExternalEnvelopeId}.");
        }

        if (Status != SignatureStatus.Pending)
            throw new InvalidOperationException($"Não é possível submeter no estado {Status}.");

        ExternalEnvelopeId = externalEnvelopeId;
        SubmittedAt = DateTimeOffset.UtcNow;
        Status = SignatureStatus.Submitted;
    }

    public void MarkSigned(string signedObjectKey, string signedHash, SignatureType signatureType, DateTimeOffset signedAt, string assertedSignerAttributesJson)
    {
        if (Status == SignatureStatus.Signed)
        {
            if (SignedHash == signedHash)
                return;

            throw new InvalidOperationException("O documento já foi selado sob um resumo diferente.");
        }

        if (ExternalEnvelopeId is null ||
            Status is not (SignatureStatus.Submitted or SignatureStatus.Pending or SignatureStatus.Failed))
            throw new InvalidOperationException($"Não é possível selar no estado {Status}.");

        if (string.IsNullOrWhiteSpace(signedObjectKey))
            throw new ArgumentException("A chave do objeto assinado não pode ser vazia.", nameof(signedObjectKey));

        EnsureIsSha256Hex(signedHash, nameof(signedHash));

        if (signatureType == SignatureType.None)
            throw new ArgumentException("O tipo de assinatura não pode ser None.", nameof(signatureType));

        SignedObjectKey = signedObjectKey.Trim();
        SignedHash = signedHash;
        SignatureType = signatureType;
        SignedAt = signedAt.ToUniversalTime();
        AssertedSignerAttributesJson = assertedSignerAttributesJson;
        Status = SignatureStatus.Signed;
    }

    public void RegisterFailure(string error)
    {
        if (Status is SignatureStatus.Signed or SignatureStatus.NotApplicable or SignatureStatus.AwaitingDoctor)
            throw new InvalidOperationException($"Não é possível registrar falha no estado {Status}.");

        AttemptCount++;
        LastAttemptAt = DateTimeOffset.UtcNow;
        LastError = error;

        Status = AttemptCount >= MaxAttempts ? SignatureStatus.Failed : SignatureStatus.Pending;
    }

    public void Authorize()
    {
        if (Status != SignatureStatus.AwaitingDoctor)
            throw new InvalidOperationException($"Só é possível autorizar no estado AwaitingDoctor, não em {Status}.");

        Status = SignatureStatus.Pending;
        QueuedAt = DateTimeOffset.UtcNow;
    }

    public void ReplaceFrozenDocument(string unsignedObjectKey, string unsignedHash)
    {
        if (!CanReplaceFrozenDocument)
            throw new InvalidOperationException($"Não é possível trocar o documento congelado no estado {Status}.");

        if (string.IsNullOrWhiteSpace(unsignedObjectKey))
            throw new ArgumentException("A chave do objeto não pode ser vazia.", nameof(unsignedObjectKey));

        EnsureIsSha256Hex(unsignedHash, nameof(unsignedHash));

        UnsignedObjectKey = unsignedObjectKey.Trim();
        UnsignedHash = unsignedHash;
        FrozenAt = DateTimeOffset.UtcNow;
    }

    public void MarkQueued() => QueuedAt = DateTimeOffset.UtcNow;

    public void ClearUnsignedObject()
    {
        if (Status != SignatureStatus.Signed)
            throw new InvalidOperationException("O PDF congelado só pode ser descartado depois da selagem.");

        UnsignedObjectKey = string.Empty;
    }

    public void Reopen()
    {
        if (Status != SignatureStatus.Failed)
            throw new InvalidOperationException($"Só é possível reabrir no estado Failed, não em {Status}.");

        AttemptCount = 0;
        LastError = null;
        Status = SignatureStatus.Pending;
    }
}
