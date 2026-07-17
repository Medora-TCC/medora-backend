using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DoctorHealthInsurance : IAuditable, ISoftDeletable
{
    public long Id { get; set; }

    public Guid DoctorId { get; set; }

    public long HealthInsuranceId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
