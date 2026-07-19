using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class MedicalRecord : IAuditable, ISoftDeletable
{
    
    public long Id { get; private set; }

    public long AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public string ContentJson { get; private set; } = string.Empty;

    public bool IsFinalized { get; private set; } = false;

    public DateTimeOffset? FinalizedAt { get; private set; }

    public void SetAlltextFromMedicalRecord(string contentJson)
    {
        if (IsFinalized)
            throw new InvalidOperationException("The medical record is finalized and cannot be modified.");

        if (string.IsNullOrWhiteSpace(contentJson))
            throw new ArgumentException("The content of the medical record cannot be empty.");

        ContentJson = contentJson.Trim();
    }

    public void FinalizeRecord()
    {
        if (IsFinalized) 
            return;

        IsFinalized = true;
        FinalizedAt = DateTimeOffset.UtcNow.ToUniversalTime();
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
