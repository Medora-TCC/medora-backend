using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DoctorSchedule : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateOnly? SpecificDate { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public int? SlotDurationMinutes { get; private set; }

    public RuleType RuleType { get; private set; }

    public AvailabilityType Type { get; private set; }

    public void SetConfiguration(
        int? dayOfWeek,
        DateOnly? specificDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? slotDurationMinutes,
        RuleType ruleType)
    {
        if (specificDate is null)
            throw new ArgumentException("SpecificDate must be provided.");

        if (SlotDurationMinutes is null)
            throw new ArgumentException("Slot duration minutes must be provided.");

        if (RuleType is RuleType.Blocked)
            throw new InvalidOperationException("Cannot set configuration for a blocked rule.");

        if (startTime >= endTime)
            throw new ArgumentException("Start time must be before end time.");

        SpecificDate = specificDate;
        StartTime = startTime;
        EndTime = endTime;
        SlotDurationMinutes = slotDurationMinutes;
        RuleType = ruleType;
    }

    
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
