using FluentValidation;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Signatures.ListDoctorSignatures;

public class ListDoctorSignaturesInputValidator : AbstractValidator<ListDoctorSignaturesInput>
{
    private const int MinPageSize = 10;
    public const int MaxPageSize = 100;

    public ListDoctorSignaturesInputValidator()
    {
        RuleFor(input => input.UserId)
            .NotEmpty()
            .WithMessage("Erro ao processar");

        RuleFor(input => input.Status)
            .IsInEnum()
            .Must(status => status is not (SignatureStatus.Signed or SignatureStatus.NotApplicable))
            .When(input => input.Status.HasValue)
            .WithMessage("Filtro de status inválido");

        RuleFor(input => input.Page)
            .GreaterThan(0)
            .WithMessage("Página deve iniciar em 1");

        RuleFor(input => input.PageSize)
            .InclusiveBetween(MinPageSize, MaxPageSize)
            .WithMessage($"O tamanho da página deve estar entre {MinPageSize} e {MaxPageSize}");
    }
}
