using FluentValidation;

namespace Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;

public class CreateRecurringScheduleInputValidator : AbstractValidator<CreateRecurringScheduleInput>
{
    public CreateRecurringScheduleInputValidator()
    {
        RuleFor(x => x.SlotDurationMinutes)
            .GreaterThan(0).WithMessage("A duração da consulta deve ser maior que zero.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(BeAKnownTimeZone).WithMessage("Fuso horário desconhecido.");

        RuleFor(x => x.RecurrenceEndDate)
            .GreaterThanOrEqualTo(x => x.RecurrenceStartDate)
            .When(x => x.RecurrenceEndDate.HasValue)
            .WithMessage("A data final da recorrência não pode ser anterior à inicial.");

        RuleFor(x => x.Shifts)
            .NotEmpty().WithMessage("Informe ao menos um turno.");

        RuleForEach(x => x.Shifts).ChildRules(shift =>
        {
            shift.RuleFor(s => s.EndTime)
                .GreaterThan(s => s.StartTime)
                .WithMessage("O horário final do turno deve ser maior que o inicial.");
        });

        RuleForEach(x => x.Shifts)
            .Must((input, shift) => IsExactMultiple(shift, input.SlotDurationMinutes))
            .WithMessage("O turno deve ser um múltiplo exato da duração da consulta.");

        RuleFor(x => x.Shifts)
            .Must(NoOverlappingShiftsOnSameDay)
            .WithMessage("Há turnos sobrepostos no mesmo dia da semana.");
    }

    private static bool BeAKnownTimeZone(string timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId)
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    private static bool IsExactMultiple(WeeklyShiftInput shift, int slotDurationMinutes)
    {
        if (slotDurationMinutes <= 0 || shift.EndTime <= shift.StartTime)
            return true;

        return (shift.EndTime - shift.StartTime).TotalMinutes % slotDurationMinutes == 0;
    }

    private static bool NoOverlappingShiftsOnSameDay(List<WeeklyShiftInput> shifts)
    {
        if (shifts is null)
            return true;

        return shifts
            .GroupBy(s => s.WeekDay)
            .All(day =>
            {
                var ordered = day.OrderBy(s => s.StartTime).ToList();
                return ordered.Zip(ordered.Skip(1), (current, next) => current.EndTime <= next.StartTime).All(ok => ok);
            });
    }
}
