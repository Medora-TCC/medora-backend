using FluentValidation;

namespace Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;

public class UpdateRecurringScheduleInputValidator : AbstractValidator<UpdateRecurringScheduleInput>
{
    public UpdateRecurringScheduleInputValidator()
    {
        RuleFor(x => x.SlotDurationMinutes)
            .GreaterThan(0).WithMessage("A duração da consulta deve ser maior que zero.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(BeAKnownTimeZone).WithMessage("Fuso horário desconhecido.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("O horário final do turno deve ser maior que o inicial.");

        RuleFor(x => x)
            .Must(IsExactMultiple)
            .WithMessage("O turno deve ser um múltiplo exato da duração da consulta.");

        RuleFor(x => x.RecurrenceEndDate)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.RecurrenceEndDate.HasValue)
            .WithMessage("A data final da recorrência não pode ser anterior à data da mudança.");

        RuleFor(x => x.EffectiveFrom)
            .Must((input, effectiveFrom) => !IsInThePast(effectiveFrom, input.TimeZoneId))
            .When(x => BeAKnownTimeZone(x.TimeZoneId))
            .WithMessage("A mudança não pode valer a partir de uma data passada.");
    }

    private static bool BeAKnownTimeZone(string timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId)
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    private static bool IsExactMultiple(UpdateRecurringScheduleInput input)
    {
        if (input.SlotDurationMinutes <= 0 || input.EndTime <= input.StartTime)
            return true;

        return (input.EndTime - input.StartTime).TotalMinutes % input.SlotDurationMinutes == 0;
    }

    private static bool IsInThePast(DateOnly effectiveFrom, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime);

        return effectiveFrom < today;
    }
}
