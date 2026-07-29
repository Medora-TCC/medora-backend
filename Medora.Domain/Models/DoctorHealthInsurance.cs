using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DoctorHealthInsurance : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public required Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public required long HealthInsuranceId { get; set; }

    public HealthInsurance HealthInsurance { get; set; } = null!;

    public bool IsActive { get; private set; } = true;

    public string ProviderCode { get; private set; } = string.Empty;

    public void ConfigureCredential(Guid doctorId, long healthInsuranceId, string providerCode)
    {
        if (string.IsNullOrWhiteSpace(providerCode))
            throw new ArgumentException("Provider code cannot be null or empty.");

        DoctorId = doctorId;
        HealthInsuranceId = healthInsuranceId;
        ProviderCode = providerCode.Trim();
        IsActive = true;
    }

    public void ToggleActiveStatus()
    {
        IsActive = !IsActive;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
