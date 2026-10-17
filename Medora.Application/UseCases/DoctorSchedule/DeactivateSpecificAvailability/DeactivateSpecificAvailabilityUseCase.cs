using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.DeactivateSpecificAvailability;

public class DeactivateSpecificAvailabilityUseCase(
    CurrentDoctorHelper currentDoctor,
    IDoctorScheduleRepository doctorScheduleRepository,
    IAppointmentRepository appointmentRepository,
    IUnitOfWork unitOfWork,
    DoctorAvailabilityCache availabilityCache)
{
    public async Task DeactivateSpecificAvailability(DeactivateSpecificAvailabilityInput input)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var rule = await doctorScheduleRepository.GetByIdAsync(input.ScheduleId, doctorId)
                   ?? throw new NotFoundException("Horário extra não encontrado.");

        if (rule.RuleType is not RuleType.Available || rule.SpecificDate is not { } date)
            throw new NotFoundException("Horário extra não encontrado.");

        if (date <= ScheduleTime.TodayIn(rule.TimeZoneId))
            throw new ArgumentException("Só é possível desativar horário extra a partir de amanhã.");

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(rule.TimeZoneId);
        var from = ScheduleTime.ToUtc(date, rule.StartTime, timeZone);
        var to = ScheduleTime.ToUtc(date, rule.EndTime, timeZone);

        var booked = (await appointmentRepository.GetActiveInRangeAsync(doctorId, from, to))
            .Select(appointment => ScheduleTime.FormatLocal(appointment.StartDateTime, timeZone))
            .ToList();

        if (booked.Count > 0)
            throw new ConflictException("Há consultas marcadas nesse horário extra. Cancele ou remarque antes de desativar.", booked);

        doctorScheduleRepository.Remove(rule);

        await unitOfWork.CommitAsync();

        await availabilityCache.InvalidateDay(doctorId, date);
    }
}
