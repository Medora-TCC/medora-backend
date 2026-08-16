using FluentValidation;
using Medora.Application.Helpers;

namespace Medora.Application.UseCases.DoctorSchedule.UpdateRecurringSchedule;

public class UpdateRecurringScheduleInputValidator : AbstractValidator<UpdateRecurringScheduleInput>
{
    public UpdateRecurringScheduleInputValidator()
    {
        RuleFor(x => x.SlotDurationMinutes)
            .GreaterThan(0).WithMessage("A duração da consulta deve ser maior que zero.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(ScheduleTime.IsKnownTimeZone).WithMessage("Fuso horário desconhecido.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("O horário final do turno deve ser maior que o inicial.");

        RuleFor(x => x)
            .Must(input => ScheduleTime.IsExactMultiple(input.StartTime, input.EndTime, input.SlotDurationMinutes))
            .WithMessage("O turno deve ser um múltiplo exato da duração da consulta.");

        RuleFor(x => x.RecurrenceEndDate)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.RecurrenceEndDate.HasValue)
            .WithMessage("A data final da recorrência não pode ser anterior à data da mudança.");

        RuleFor(x => x.EffectiveFrom)
            .Must((input, effectiveFrom) => !ScheduleTime.IsInThePast(effectiveFrom, input.TimeZoneId))
            .When(x => ScheduleTime.IsKnownTimeZone(x.TimeZoneId))
            .WithMessage("A mudança não pode valer a partir de uma data passada.");
    }

}
