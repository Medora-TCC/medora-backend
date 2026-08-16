using FluentValidation;

namespace Medora.Application.UseCases.DoctorSchedule.CreateBlock;

public class CreateBlockInputValidator : AbstractValidator<CreateBlockInput>
{
    public CreateBlockInputValidator()
    {
        RuleFor(x => x.EndTime)
            .GreaterThan(x => x.StartTime)
            .WithMessage("O horário final do bloqueio deve ser maior que o inicial.");

        RuleFor(x => x.TimeZoneId)
            .NotEmpty().WithMessage("O fuso horário é obrigatório.")
            .Must(timeZoneId => TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _))
            .WithMessage("Fuso horário desconhecido.");
    }
}
