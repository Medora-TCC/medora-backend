namespace Medora.Application.UseCases.MedicalRecords.GetByAppointment;

public record GetMedicalRecordByAppointmentInput(Guid UserId, long AppointmentId);
