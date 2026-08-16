using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

public class Appointment : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }

    public Guid PatientId { get; set; }

    public Patient Patient { get; set; } = null!;

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateTimeOffset StartDateTime { get; private set; }

    public DateTimeOffset EndDateTime { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public AvailabilityType Type { get; private set; }

    public string? LocationAddress { get; private set; }

    public void SetAppointmentDetails(
        DateTimeOffset startDateTime,
        DateTimeOffset endDateTime,
        AppointmentStatus status,
        AvailabilityType type,
        string locationAddress)
    {
        if (type == AvailabilityType.InPerson && string.IsNullOrWhiteSpace(locationAddress))
            throw new ArgumentException("Location address cannot be null or empty.");

        if (startDateTime.ToUniversalTime() < DateTimeOffset.UtcNow)
            throw new ArgumentException("Start date and time cannot be earlier than the current date and time.");

        if (startDateTime >= endDateTime)
            throw new ArgumentException("Start date and time must be earlier than end date and time.");

        StartDateTime = startDateTime.ToUniversalTime();
        EndDateTime = endDateTime.ToUniversalTime();
        Status = status;
        Type = type;
        LocationAddress = string.IsNullOrWhiteSpace(locationAddress)
            ? null
            : locationAddress.Trim();
    }

    public void Cancel()
    {
        if (Status is AppointmentStatus.Completed)
            throw new InvalidOperationException("A completed appointment cannot be canceled.");

        if (Status is AppointmentStatus.Canceled)
            return;

        Status = AppointmentStatus.Canceled;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
