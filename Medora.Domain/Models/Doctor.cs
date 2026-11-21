using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Doctor : IAuditable, ISoftDeletable
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid PersonId { get; set; }

    public Person Person { get; set; } = null!;

    public Address? Address { get; set; }

    public DoctorStatus Status { get; set; }

    /// <summary>
    /// Gets the teleconsultation price defined by the doctor. Null when not defined yet.
    /// </summary>
    public decimal? TeleconsultationPrice { get; private set; }

    /// <summary>
    /// Defines the teleconsultation price.
    /// </summary>
    /// <param name="price">The price, which must be greater than zero.</param>
    public void SetTeleconsultationPrice(decimal price)
    {
        if (price <= 0)
            throw new ArgumentException("Price must be greater than zero.", nameof(price));

        TeleconsultationPrice = price;
    }

    /// <summary>
    /// Gets the type of the Pix key where the doctor receives the payouts. Null when not registered yet.
    /// </summary>
    public PixKeyType? PixKeyType { get; private set; }

    /// <summary>
    /// Gets the Pix key where the doctor receives the payouts. Null when not registered yet.
    /// </summary>
    public string? PixKey { get; private set; }

    /// <summary>
    /// Registers the Pix key that receives the payouts.
    /// </summary>
    /// <param name="type">The key type.</param>
    /// <param name="key">The key, already validated and normalized.</param>
    public void SetPixKey(PixKeyType type, string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ArgumentException("Pix key is required.", nameof(key));

        PixKeyType = type;
        PixKey = key;
    }

    public string? Bio { get; private set; }
    public List<string> Languages { get; private set; } = [];

    public ICollection<DoctorEducation> Educations { get; private set; } = [];
    public ICollection<DoctorExperience> Experiences { get; private set; } = [];

    private const int MaxBioLength = 2000;
    private const int MaxLanguages = 10;

    public void UpdateAbout(string? bio, IEnumerable<string> languages)
    {
        var normalizedBio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        if (normalizedBio?.Length > MaxBioLength)
            throw new ArgumentException($"A apresentação pode ter no máximo {MaxBioLength} caracteres.");

        var normalizedLanguages = languages
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim().ToLower())
            .Distinct()
            .ToList();

        if (normalizedLanguages.Count > MaxLanguages)
            throw new ArgumentException($"Informe no máximo {MaxLanguages} idiomas.");

        if (normalizedLanguages.Any(l => l.Length != 2))
            throw new ArgumentException("Idioma inválido.");

        Bio = normalizedBio;
        Languages = normalizedLanguages;
    }

    public ICollection<ProfessionalRegistration> ProfessionalRegistration { get; set; } = new List<ProfessionalRegistration>();

    public ICollection<RqeDoctor> RqeDoctors { get; set; } = new List<RqeDoctor>();
    
    public bool AwaitingFirstVerification { get; private set; }
    
    public void MarkAwaitingFirstVerification() => AwaitingFirstVerification = true;

    /// <summary>
    /// Data da última confirmação bem-sucedida do CRM/RQE no conselho. Nula enquanto o médico nunca foi verificado.
    /// </summary>
    public DateTime? VerificationDate { get; private set; }

    public void MarkCredentialsVerified(DateTime verifiedAtUtc) => VerificationDate = verifiedAtUtc;

    public VerificationStatus VerificationStatus { get; set; }

    public DateTime? LastQueuedVerificationAt { get; set; }

    /// <summary>Quantos desfechos inconclusivos seguidos a verificação teve desde a última resposta conclusiva.</summary>
    public int InconclusiveVerificationAttempts { get; private set; }

    /// <summary>Quando ocorreu o primeiro desfecho inconclusivo da sequência atual; marca o início da janela de 72 horas.</summary>
    public DateTime? FirstInconclusiveVerificationAt { get; private set; }

    /// <summary>Quando o job deve reenfileirar a verificação após um inconclusivo. Nulo fora de reagendamento.</summary>
    public DateTime? NextVerificationAttemptAt { get; private set; }

    /// <summary>
    /// Registra uma resposta conclusiva do conselho: aplica o status (aprovado ou rejeitado),
    /// renova a data da verificação e encerra qualquer reagendamento em curso.
    /// </summary>
    public void RegisterConclusiveVerification(DoctorStatus status, DateTime now)
    {
        Status = status;
        VerificationDate = now;
        VerificationStatus = VerificationStatus.Completed;
        InconclusiveVerificationAttempts = 0;
        FirstInconclusiveVerificationAt = null;
        NextVerificationAttemptAt = null;
        AwaitingFirstVerification = false;
        VerificationRejectionReason = null;
    }

    /// <summary>
    /// Registra um desfecho inconclusivo (a API não respondeu de forma confiável). Não mexe em
    /// <see cref="Status"/> nem em <see cref="VerificationDate"/>: o médico segue como estava e só a
    /// próxima tentativa é agendada, conforme <see cref="VerificationRetrySchedule"/>.
    /// </summary>
    public void RegisterInconclusiveVerification(DateTime now)
    {
        FirstInconclusiveVerificationAt ??= now;
        InconclusiveVerificationAttempts++;
        NextVerificationAttemptAt = VerificationRetrySchedule.NextAttemptAt(FirstInconclusiveVerificationAt.Value, now);
        VerificationStatus = VerificationStatus.Inconclusive;
    }
    
    public const int MaxRegistrationCorrectionAttempts = 5;
 
    /// <summary>Motivo da última rejeição na verificação do CRM (o mesmo texto do e-mail). Nulo se não rejeitado.</summary>
    public string? VerificationRejectionReason { get; private set; }
    
    /// <summary>Quantas vezes o médico reenviou o cadastro corrigido. Limita o uso (cada consulta ao CFM é cobrada).</summary>
    public int RegistrationCorrectionAttempts { get; private set; }
 
    public bool CanCorrectRegistration =>
        Status == DoctorStatus.Rejected
        && VerificationStatus == VerificationStatus.Completed
        && RegistrationCorrectionAttempts < MaxRegistrationCorrectionAttempts;
 
    public int CorrectionAttemptsLeft => Math.Max(0, MaxRegistrationCorrectionAttempts - RegistrationCorrectionAttempts);
 
    /// <summary>Rejeição conclusiva, guardando o motivo para a tela de correção.</summary>
    public void RegisterRejection(string reason, DateTime now)
    {
        RegisterConclusiveVerification(DoctorStatus.Rejected, now);
        VerificationRejectionReason = reason;
    }
 
    /// <summary>
    /// Reenvio do cadastro corrigido: volta para "verificação pendente" no fluxo de PRIMEIRA verificação
    /// (AwaitingFirstVerification), que é o consumido pela fila doctor_registration_queue.
    /// </summary>
    public void ResubmitForVerification(DateTime now)
    {
        if (!CanCorrectRegistration)
            throw new InvalidOperationException("O cadastro não está aguardando correção.");
 
        RegistrationCorrectionAttempts++;
        Status = DoctorStatus.Pending;
        VerificationStatus = VerificationStatus.Pending;
        VerificationDate = null;
        VerificationRejectionReason = null;
        AwaitingFirstVerification = true;
        LastQueuedVerificationAt = now;
        InconclusiveVerificationAttempts = 0;
        FirstInconclusiveVerificationAt = null;
        NextVerificationAttemptAt = null;
    }


    public DateTime? DeletedAt { get ; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
