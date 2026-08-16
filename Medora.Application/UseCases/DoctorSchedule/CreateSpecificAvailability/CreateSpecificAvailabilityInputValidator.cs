using FluentValidation;

namespace Medora.Application.UseCases.DoctorSchedule.CreateSpecificAvailability;

public class CreateSpecificAvailabilityInputValidator : AbstractValidator<CreateSpecificAvailabilityInput>
{
    public CreateSpecificAvailabilityInputValidator()
    {
        RuleFor(x => x.SlotDurationMinutes)
            .GreaterThan(0).WithMessage("A duração da consulta deve ser maior que zero.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(BeAKnownTimeZone).WithMessage("Fuso horário desconhecido.");

        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("O horário final deve ser maior que o inicial.");

        RuleFor(x => x)
            .Must(IsExactMultiple)
            .WithMessage("O período deve ser um múltiplo exato da duração da consulta.");

        RuleFor(x => x.Date)
            .Must((input, date) => !IsInThePast(date, input.TimeZoneId))
            .When(x => BeAKnownTimeZone(x.TimeZoneId))
            .WithMessage("Não é possível abrir agenda em uma data passada.");
    }

    private static bool BeAKnownTimeZone(string timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId)
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    private static bool IsExactMultiple(CreateSpecificAvailabilityInput input)
    {
        if (input.SlotDurationMinutes <= 0 || input.EndTime <= input.StartTime)
            return true;

        return (input.EndTime - input.StartTime).TotalMinutes % input.SlotDurationMinutes == 0;
    }

    private static bool IsInThePast(DateOnly date, string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime);

        return date < today;
    }
}
