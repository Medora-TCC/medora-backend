using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public record DailyScheduleSlotOutput(
    long ScheduleId,
    string Time,
    DateTime StartDateTime,
    DateTime EndDateTime,
    AppointmentStatus Status,
    AvailabilityType Type,
    Guid? PatientId,
    string? PatientName,
    long? AppointmentId
);
