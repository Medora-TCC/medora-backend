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

    /// <summary>Validade em dias, mantida para recalcular a expiração quando o médico autoriza a assinatura.</summary>
    public int ValidForDays { get; private set; }

    public DateTimeOffset ExpirationDate { get; private set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public void Freeze(string contentText, int validForDays, string secretCode)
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

        if (validForDays <= 0)
            throw new ArgumentException(
                "A validade deve ser de pelo menos 1 dia.", nameof(validForDays));

        ContentText = contentText.Trim();
        SecretCode = secretCode;
        ValidForDays = validForDays;
        ExpirationDate = DateTimeOffset.UtcNow.AddDays(validForDays);
    }

    /// <summary>Reinicia a validade a partir de agora (autorização manual da assinatura).</summary>
    public void RenewExpiration() => ExpirationDate = DateTimeOffset.UtcNow.AddDays(ValidForDays);

    public void MarkAsDispensed() => IsDispensed = true;
}
