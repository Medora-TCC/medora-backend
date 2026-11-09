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

    public ICollection<ProfessionalRegistration> ProfessionalRegistration { get; set; } = new List<ProfessionalRegistration>();

    public ICollection<RqeDoctor> RqeDoctors { get; set; } = new List<RqeDoctor>();

    public DateTime? VerificationDate { get; private set; }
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

    public DateTime? DeletedAt { get ; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
