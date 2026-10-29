namespace Medora.Application.UseCases.Telemedicine.Queries;

public record TeleAppointmentRoomQuery(
        long AppointmentId,
        string MeetingUrl,
        string Platform,
        string MeetingCode,
        bool IsTermDoctorAccepted,
        bool IsTermPatientAccepted
    );