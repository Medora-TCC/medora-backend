using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Validators;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public class TeleAppointmentValidator(IDoctorQueries doctorQueries) : ITeleAppointmentValidator
{
    public async Task<AppointmentRoomQuery> ValidateAndGetAppointment(
        AppointmentRoomQuery? appointment,
        TelemedicinePayload payload)
    {
        if (appointment is null)
            throw new NotFoundException("Appointment not found");

        EnsureIsDoctor(payload.UserRole);

        var doctorId = await GetDoctorId(payload.UserId);

        EnsureIsParticipant(appointment, doctorId);

        return appointment;
    }

    private static void EnsureIsDoctor(string userRole)
    {
        if (userRole != "DOCTOR")
            throw new UnauthorizedAccessException("User is not a doctor");
    }

    private async Task<Guid> GetDoctorId(Guid userId)
    {
        var doctorId = await doctorQueries.GetDoctorIdByUserId(userId);

        if (doctorId is not Guid id)
            throw new NotFoundException("User not found");

        return id;
    }

    private static void EnsureIsParticipant(AppointmentRoomQuery appointment, Guid doctorId)
    {
        if (appointment.DoctorId != doctorId)
            throw new UnauthorizedAccessException("User is not in this appointment");
    }
}