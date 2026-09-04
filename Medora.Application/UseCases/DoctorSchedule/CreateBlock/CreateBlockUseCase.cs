using FluentValidation;
using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.DoctorSchedule.CreateBlock;

public class CreateBlockUseCase(
    IValidator<CreateBlockInput> validator,
    CurrentDoctorHelper currentDoctor,
    IAppointmentQueries appointmentQueries,
    IDoctorScheduleRepository doctorScheduleRepository,
    IAppointmentRepository appointmentRepository,
    IMessageBus messageBus,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    // TODO: Atualmente bloqueia se o médico tentar cancelar com menos de 72 horas de antecedência.
    // Quando for implementado o reembolso, preciso integrar aqui. 
    private static readonly TimeSpan MinimumCancellationNotice = TimeSpan.FromHours(72);

    public async Task<CreateBlockOutput> CreateBlock(CreateBlockInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(input.TimeZoneId);
        var start = ScheduleTime.ToUtc(input.Date, input.StartTime, timeZone);
        var end = ScheduleTime.ToUtc(input.Date, input.EndTime, timeZone);

        var appointments = await appointmentRepository.GetActiveInRangeAsync(doctorId, start, end);

        EnsureAllCancellableWithNotice(appointments, timeZone);

        foreach (var appointment in appointments)
            appointment.Cancel();

        var block = new Domain.Models.DoctorSchedule { DoctorId = doctorId };
        block.SetBlock(input.Date, input.StartTime, input.EndTime, input.TimeZoneId);

        await doctorScheduleRepository.AddRangeAsync([block]);

        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateDay(doctorId, input.Date);

        var contacts = await appointmentQueries.GetNotificationContacts([.. appointments.Select(a => a.Id)]);

        foreach (var contact in contacts)
            await NotifyBothSides(contact, timeZone);

        return new CreateBlockOutput(block.Id, appointments.Count);
    }


    private static void EnsureAllCancellableWithNotice(List<Appointment> appointments, TimeZoneInfo timeZone)
    {
        var deadline = DateTimeOffset.UtcNow + MinimumCancellationNotice;

        var tooClose = appointments
            .Where(appointment => appointment.StartDateTime < deadline)
            .Select(appointment => ScheduleTime.FormatLocal(appointment.StartDateTime, timeZone))
            .ToList();

        if (tooClose.Count > 0)
            throw new ConflictException("Há consultas com menos de 72 horas de antecedência nesta faixa. ", tooClose);
    }

    private async Task NotifyBothSides(AppointmentNotificationQuery appointment, TimeZoneInfo timeZone)
    {
        var when = ScheduleTime.FormatLocal(appointment.StartDateTime, timeZone);

        foreach (var (email, name) in new[]
        {
            (appointment.PatientEmail, appointment.PatientName),
            (appointment.DoctorEmail, appointment.DoctorName)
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
                    ["doctor_name"] = appointment.DoctorName,
                    ["patient_name"] = appointment.PatientName,
                    ["support_email"] = "contatomedora@gmail.com.br"
                }));
        }
    }

}
