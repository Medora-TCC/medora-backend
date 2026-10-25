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
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Appointments.ScheduleAppointment;

public class ScheduleAppointmentUseCase(
    IValidator<ScheduleAppointmentInput> validator,
    CurrentPatientHelper currentPatient,
    DoctorAvailabilityReader availabilityReader,
    IAppointmentQueries appointmentQueries,
    IAppointmentRepository appointmentRepository,
    ITeleAppointmentRepository teleAppointmentRepository,
    IMessageBus messageBus,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache,
    TeleconsultationPriceHelper priceHelper)
{
    public async Task<ScheduleAppointmentOutput> ScheduleAppointment(ScheduleAppointmentInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var patientId = await currentPatient.ResolvePatientId(input.UserId);

        var slotsByDay = await availabilityReader.Read(input.DoctorId, input.Date, input.Date);

        var slot = slotsByDay.TryGetValue(input.Date, out var slots)
            ? slots.FirstOrDefault(candidate => candidate.SlotTime == input.SlotTime)
            : null;

        if (slot is null)
            throw new ConflictException("Esse horário não está mais disponível.");

        EnsureTypeIsOffered(slot, input.Type);

        var appointment = Appointment.Schedule(
            patientId,
            input.DoctorId,
            new DateTimeOffset(slot.StartDateTime, TimeSpan.Zero),
            new DateTimeOffset(slot.EndDateTime, TimeSpan.Zero),
            input.Type,
            slot.TimeZoneId);

        // O preço é congelado aqui: mudanças futuras no valor do médico não afetam esta consulta.
        if (input.Type == AvailabilityType.Online)
            appointment.SetPrice(await priceHelper.Resolve(input.DoctorId));

        await appointmentRepository.AddAsync(appointment);

        // A sala nasce junto com a teleconsulta: o termo de consentimento e o painel do médico dependem dela.
        if (input.Type == AvailabilityType.Online)
            await teleAppointmentRepository.AddAsync(TeleAppointment.For(appointment));

        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateDay(input.DoctorId, input.Date);

        await NotifyBothSides(appointment.Id, slot.TimeZoneId);

        return new ScheduleAppointmentOutput(
            appointment.Id,
            appointment.StartDateTime,
            appointment.EndDateTime,
            appointment.Status,
            appointment.Type);
    }

    private static void EnsureTypeIsOffered(AvailableSlotQuery slot, AvailabilityType requested)
    {
        if (slot.Type is AvailabilityType.Any || slot.Type == requested)
            return;

        throw new ConflictException($"Esse horário é atendido apenas na modalidade '{slot.Type}'.");
    }

    private async Task NotifyBothSides(long appointmentId, string timeZoneId)
    {
        var contacts = await appointmentQueries.GetNotificationContacts([appointmentId]);

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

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
                    "Consulta agendada - Medora",
                    "AppointmentScheduled",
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
