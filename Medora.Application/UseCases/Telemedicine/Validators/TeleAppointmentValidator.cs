using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public class TeleAppointmentValidator(IDoctorQueries doctorQueries)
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
        EnsureIsConfirmed(appointment);
        
        ValidateAppointmentDateTime(appointment);
        
        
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

    private static void ValidateAppointmentDateTime(AppointmentRoomQuery appointment)
    {
        //todo revisar regra de negocio
        
    }

    private static void EnsureIsConfirmed(AppointmentRoomQuery appointment)
    {
        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException("Appointment is not confirmed");
        }
    }
}