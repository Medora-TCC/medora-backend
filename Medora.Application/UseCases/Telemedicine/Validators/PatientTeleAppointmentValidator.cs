using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Telemedicine.Queries;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public class PatientTeleAppointmentValidator(IPatientQueries patientQueries) : TeleAppointmentValidatorBase
{
    protected override void EnsureRole(string userRole)
    {
        if (userRole != "PATIENT")
            throw new UnauthorizedAccessException("Patient is not a patient");
    }

    protected override async Task<Guid> GetParticipantId(Guid userId)
    {
        var patientId = await patientQueries.GetPatientIdByUserId(userId);

        if (patientId is not Guid id)
            throw new NotFoundException("Patient not found");

        return id;
    }

    protected override void EnsureIsParticipant(AppointmentRoomQuery appointment, Guid participantId)
    {
        if (appointment.PatientId != participantId)
            throw new UnauthorizedAccessException("Patient is not in this appointment");
    }
}