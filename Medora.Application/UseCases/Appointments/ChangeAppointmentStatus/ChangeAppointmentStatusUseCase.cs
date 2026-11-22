using FluentValidation;
using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Application.UseCases.Payments;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;

public class ChangeAppointmentStatusUseCase(
    IValidator<ChangeAppointmentStatusInput> validator,
    AppointmentAccessHelper appointmentAccess,
    IAppointmentQueries appointmentQueries,
    IMessageBus messageBus,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache,
    SettlePaymentOnCancellationUseCase settlePayment,
    IEmailDispatcherService emailDispatcher)
{
    private static readonly TimeSpan PatientNotice = TimeSpan.FromHours(24);
    private static readonly TimeSpan DoctorNotice = TimeSpan.FromHours(72);

    public async Task ChangeAppointmentStatus(ChangeAppointmentStatusInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var access = await appointmentAccess.Resolve(input.UserId, input.AppointmentId);

        var appointment = access.Appointment;

        switch (input.Change)
        {
            case AppointmentStatusChange.Confirmed:
                EnsureIs(access.AsDoctor, "Só o médico pode confirmar a consulta.");
                appointment.Confirm();
                break;

            case AppointmentStatusChange.Completed:
                EnsureIs(access.AsDoctor, "Só o médico pode concluir a consulta.");
                appointment.Complete();
                break;

            case AppointmentStatusChange.Absent:
                EnsureIs(access.AsDoctor, "Só o médico pode registrar ausência.");
                appointment.MarkAbsent();
                // O médico não pode receber por consulta não realizada (art. 59 do Código de Ética Médica,
                // Despacho COJUR/CFM 060/2022): o paciente que falta é reembolsado e não há repasse.
                await settlePayment.ExecuteAsync(appointment, RefundReason.PatientNoShow);
                break;

            case AppointmentStatusChange.Canceled:
                EnsureNotice(appointment.StartDateTime, access.AsPatient ? PatientNotice : DoctorNotice);
                // Primeiro valida a transição, depois mexe no dinheiro: se o gateway falhar, nada é gravado.
                appointment.Cancel();
                await settlePayment.ExecuteAsync(
                    appointment,
                    access.AsPatient ? RefundReason.PatientCancellation : RefundReason.AdministrativeDecision);
                break;
        }

        await unitOfWork.CommitAsync();

        if (input.Change is AppointmentStatusChange.Canceled)
            await AnnounceCancellation(appointment.Id, appointment.DoctorId, appointment.StartDateTime, appointment.TimeZoneId);

        if (input.Change is AppointmentStatusChange.Confirmed)
            await emailDispatcher.SendAppointmentConfirmedAsync(appointment.Id, appointment.TimeZoneId);
    }

    private static void EnsureIs(bool allowed, string message)
    {
        if (!allowed)
            throw new UnauthorizedAccessException(message);
    }

    private static void EnsureNotice(DateTimeOffset startDateTime, TimeSpan notice)
    {
        if (startDateTime >= DateTimeOffset.UtcNow + notice)
            return;

        throw new ConflictException($"O cancelamento precisa ser feito com pelo menos {notice.TotalHours:0} horas de antecedência.");
    }

    private async Task AnnounceCancellation(long appointmentId, Guid doctorId, DateTimeOffset startDateTime, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        await availabilityCache.InvalidateDay(doctorId, ScheduleTime.LocalDate(startDateTime, timeZone));

        var contacts = await appointmentQueries.GetNotificationContacts([appointmentId]);

        foreach (var contact in contacts)
        {
            var when = ScheduleTime.FormatLocal(contact.StartDateTime, timeZone);

            foreach (var (email, name) in new[]
            {
                (contact.PatientEmail, contact.PatientName),
                (contact.DoctorEmail, contact.DoctorName)
            })
            {
                await messageBus.PublishAsync("email_queue", new SendEmailMessage(
                    email,
                    "Consulta cancelada - Medora",
                    "AppointmentCanceled",
                    new Dictionary<string, string>
                    {
                        ["recipient_name"] = name,
                        ["appointment_datetime"] = when,
                        ["doctor_name"] = contact.DoctorName,
                        ["patient_name"] = contact.PatientName
                    }));
            }
        }
    }
}
