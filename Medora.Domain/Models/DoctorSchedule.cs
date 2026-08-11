using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class DoctorSchedule : IAuditable, ISoftDeletable
{
    public long Id { get; }

    public Guid DoctorId { get; set; }

    public DateOnly? SpecificDate { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }
    
    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
    
    public DateTime? DeletedAt { get; set; }

    public int? SlotDurationMinutes { get; private set; }

    public RuleType RuleType { get; private set; }

    public AvailabilityType Type { get; }

    public string TimeZoneId { get; private set; } = DefaultTimeZoneId;

    public const string DefaultTimeZoneId = "America/Sao_Paulo";

    public Doctor Doctor { get; set; } = null!;

    public void SetConfiguration(
        DateOnly? specificDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int? slotDurationMinutes,
        RuleType ruleType,
        string timeZoneId)
    {
        if (specificDate is null)
            throw new ArgumentException("SpecificDate must be provided.");

        if (string.IsNullOrWhiteSpace(timeZoneId))
            throw new ArgumentException("TimeZoneId must be provided.");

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
        TimeZoneId = timeZoneId;
    }
}
