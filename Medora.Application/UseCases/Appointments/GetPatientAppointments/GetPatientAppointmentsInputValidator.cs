using FluentValidation;

namespace Medora.Application.UseCases.Appointments.GetPatientAppointments;

public class GetPatientAppointmentsInputValidator : AbstractValidator<GetPatientAppointmentsInput>
{
    public const int MaxPageSize = 100;

    public GetPatientAppointmentsInputValidator()
    {
        RuleFor(input => input.Filter)
            .IsInEnum()
            .WithMessage("Filtro inválido.");

        RuleFor(input => input.Page)
            .GreaterThan(0)
            .WithMessage("A página começa em 1.");

        RuleFor(input => input.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");
    }
}
