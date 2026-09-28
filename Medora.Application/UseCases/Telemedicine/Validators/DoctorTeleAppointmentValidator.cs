using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Exceptions;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public class DoctorTeleAppointmentValidator(IDoctorQueries doctorQueries) : TeleAppointmentValidatorBase
{
    protected override void EnsureRole(string userRole)
    {
        if (userRole != "doctor")
            throw new UnauthorizedAccessException("User is not a doctor");
    }

    protected override async Task<Guid> GetParticipantId(Guid userId)
    {
        var doctorId = await doctorQueries.GetDoctorIdByUserId(userId);

        if (doctorId is not Guid id)
            throw new NotFoundException("Doctor not found");

        return id;
    }

    protected override void EnsureIsParticipant(AppointmentRoomQuery appointment, Guid participantId)
    {
        if (appointment.DoctorId != participantId)
            throw new UnauthorizedAccessException("Doctor is not in this appointment");
    }
}