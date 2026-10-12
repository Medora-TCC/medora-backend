using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Rate : IAuditable, ISoftDeletable
{
    public long Id { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public short RatePoint { get; private set; }

    public void SetRatePoint(short ratePoint)
    {
        if (ratePoint is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(ratePoint), "A nota deve ser entre 1 e 5.");
        RatePoint = ratePoint;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
