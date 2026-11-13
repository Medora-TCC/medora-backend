using FluentValidation;

namespace Medora.Application.UseCases.Prescriptions.Issue;

public class IssuePrescriptionInputValidator : AbstractValidator<IssuePrescriptionInput>
{
    private const int MaxValidityDays = 180;

    public IssuePrescriptionInputValidator()
    {
        RuleFor(input => input.ContentText)
            .NotEmpty().WithMessage("O conteúdo da receita não pode ser vazio.")
            .MaximumLength(8000).WithMessage("O conteúdo da receita é longo demais.");

        RuleFor(input => input.ValidForDays)
            .InclusiveBetween(1, MaxValidityDays)
            .WithMessage($"O prazo de validade deve estar entre 1 e {MaxValidityDays} dias.");

        RuleFor(input => input.Mode)
            .IsInEnum().WithMessage("O modo de assinatura é inválido.");

        RuleFor(input => input.MedicalRecordId)
            .GreaterThan(0);
    }
}
