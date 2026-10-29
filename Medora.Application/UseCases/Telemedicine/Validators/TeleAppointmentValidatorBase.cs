using Medora.Application.Exceptions;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public abstract class TeleAppointmentValidatorBase
{
    public async Task<AppointmentRoomQuery> ValidateAndGetAppointment(
        AppointmentRoomQuery? appointment,
        TelemedicinePayload payload)
    {
        if (appointment is null)
            throw new NotFoundException("Appointment not found");

        EnsureRole(payload.UserRole);

        var participantId = await GetParticipantId(payload.UserId);

        EnsureIsParticipant(appointment, participantId);
        EnsureIsConfirmed(appointment);
        ValidateAppointmentDateTime(appointment);

        return appointment;
    }

    protected abstract void EnsureRole(string userRole);
    protected abstract Task<Guid> GetParticipantId(Guid userId);
    protected abstract void EnsureIsParticipant(AppointmentRoomQuery appointment, Guid participantId);

    private static void EnsureIsConfirmed(AppointmentRoomQuery appointment)
    {
        if (appointment.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("Appointment is not confirmed");
    }

    private static void ValidateAppointmentDateTime(AppointmentRoomQuery appointment)
    {
        //todo revisar regra de negocio
    }
}