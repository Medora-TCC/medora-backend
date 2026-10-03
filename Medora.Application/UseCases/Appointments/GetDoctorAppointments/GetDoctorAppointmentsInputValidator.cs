using FluentValidation;

namespace Medora.Application.UseCases.Appointments.GetDoctorAppointments;

public class GetDoctorAppointmentsInputValidator : AbstractValidator<GetDoctorAppointmentsInput>
{
    private const int MinPageSize = 10;
    public const int MaxPageSize = 100;

    public GetDoctorAppointmentsInputValidator()
    {
        RuleFor(input => input.UserId)
            .NotEmpty()
            .WithMessage("Erro ao processar");
        
        RuleFor(input => input.Filter)
            .IsInEnum()
            .WithMessage("Filtro Inválido");

        RuleFor(input => input.Page)
            .GreaterThan(0)
            .WithMessage("Página deve iniciar em 1");

        RuleFor(input => input.PageSize)
            .InclusiveBetween(MinPageSize, MaxPageSize)
            .WithMessage($"O tamanho da página deve estar entre {MinPageSize} e {MaxPageSize}");
    }
}