using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public record DailyScheduleSlotOutput(
    long Id,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string Time,
    AppointmentStatus Status,
    AvailabilityType Type,
    Guid? PatientId,
    string? PatientName,
    long? AppointmentId
);
