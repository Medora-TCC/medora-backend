using FluentValidation;
using Medora.Application.Helpers;

namespace Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;

public class CreateSpecificAvailabilityInputValidator : AbstractValidator<CreateSpecificAvailabilityInput>
{
    public CreateSpecificAvailabilityInputValidator()
    {
        RuleFor(x => x.SlotDurationMinutes)
            .GreaterThan(0).WithMessage("A duração da consulta deve ser maior que zero.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(ScheduleTime.IsKnownTimeZone).WithMessage("Fuso horário desconhecido.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("O horário final deve ser maior que o inicial.");

        RuleFor(x => x)
            .Must(input => ScheduleTime.IsExactMultiple(input.StartTime, input.EndTime, input.SlotDurationMinutes))
            .WithMessage("O período deve ser um múltiplo exato da duração da consulta.");

        RuleFor(x => x.Date)
            .Must((input, date) => !ScheduleTime.IsInThePast(date, input.TimeZoneId))
            .When(x => ScheduleTime.IsKnownTimeZone(x.TimeZoneId))
            .WithMessage("Não é possível abrir agenda em uma data passada.");
    }

}
