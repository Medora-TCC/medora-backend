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
    public DateTime? DeletedAt { get ; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
