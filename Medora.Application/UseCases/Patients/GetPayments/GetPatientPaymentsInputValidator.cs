using FluentValidation;

namespace Medora.Application.UseCases.Patients.GetPayments;

public class GetPatientPaymentsInputValidator : AbstractValidator<GetPatientPaymentsInput>
{
    public const int MaxPageSize = 100;

    public GetPatientPaymentsInputValidator()
    {
        RuleFor(input => input.Page)
            .GreaterThan(0)
            .WithMessage("A página começa em 1.");

        RuleFor(input => input.PageSize)
            .InclusiveBetween(1, MaxPageSize)
            .WithMessage($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");
    }
}
