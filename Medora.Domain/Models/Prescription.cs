using System.Text.RegularExpressions;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class Prescription : IAuditable, ISoftDeletable
{
    private static readonly Regex Alphanumeric = new("^[A-Za-z0-9]+$", RegexOptions.Compiled);

    public long Id { get; private set; }

    public Guid PublicId { get; private set; } = Guid.NewGuid();

    public long MedicalRecordId { get; set; }

    public MedicalRecord MedicalRecord { get; set; } = null!;

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public string ContentText { get; private set; } = string.Empty;

    /// <summary>
    /// O <c>_secretCode</c> da especificação SBIS/ITI (item 9.1): informado pelo paciente
    /// para liberar o acesso à receita. Nunca é impresso no PDF.
    /// </summary>
    public string SecretCode { get; private set; } = string.Empty;

    public bool IsDispensed { get; private set; }

    public DateTimeOffset ExpirationDate { get; private set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public void Freeze(string contentText, DateTimeOffset expirationDate, string secretCode)
    {
        if (string.IsNullOrWhiteSpace(contentText))
            throw new ArgumentException("O conteúdo da receita não pode ser vazio.", nameof(contentText));

        if (string.IsNullOrWhiteSpace(secretCode))
            throw new ArgumentException("O código secreto não pode ser vazio.", nameof(secretCode));

        if (secretCode.Length > 64)
            throw new ArgumentException(
                "O código secreto pode ter no máximo 64 caracteres.", nameof(secretCode));

        if (!Alphanumeric.IsMatch(secretCode))
            throw new ArgumentException(
                "O código secreto deve ser alfanumérico.", nameof(secretCode));

        if (expirationDate <= DateTimeOffset.UtcNow)
            throw new ArgumentException(
                "A data de validade deve estar no futuro.", nameof(expirationDate));

        ContentText = contentText.Trim();
        SecretCode = secretCode;
        ExpirationDate = expirationDate.ToUniversalTime();
    }

    public void MarkAsDispensed() => IsDispensed = true;
}
