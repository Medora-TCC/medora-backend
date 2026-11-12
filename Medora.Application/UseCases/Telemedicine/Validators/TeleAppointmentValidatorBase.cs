using Medora.Application.Exceptions;
using Medora.Application.UseCases.Telemedicine.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Telemedicine.Validators;

public abstract class TeleAppointmentValidatorBase
{
    private static readonly TimeSpan EarlyEntryWindow = TimeSpan.FromMinutes(5);
    // tolerância depois do fim, a mesma da sala no Redis: dá para voltar se a conexão cair no final
    private static readonly TimeSpan LateEntryGrace = TimeSpan.FromMinutes(15);
    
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
        var now = DateTimeOffset.UtcNow;
        var opensAt = appointment.StartDateTime - EarlyEntryWindow;

        if (now < opensAt)
            throw new InvalidOperationException("Appointment is not available yet.");

        if (now > appointment.EndDateTime + LateEntryGrace)
            throw new InvalidOperationException("Appointment has already ended.");
    }
}