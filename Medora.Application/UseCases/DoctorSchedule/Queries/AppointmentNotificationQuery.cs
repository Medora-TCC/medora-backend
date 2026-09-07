namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record AppointmentNotificationQuery(long AppointmentId, DateTime StartDateTime, string PatientEmail, string PatientName, string DoctorEmail, string DoctorName);
