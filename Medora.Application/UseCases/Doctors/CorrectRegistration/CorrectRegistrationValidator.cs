using FluentValidation;

namespace Medora.Application.UseCases.Doctors.CorrectRegistration;

public class CorrectRegistrationRequestValidator : AbstractValidator<CorrectRegistrationInput>
{
    private static readonly HashSet<string> States =
    [
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA", "PB", "PR",
        "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
    ];

    public CorrectRegistrationRequestValidator()
    {
        // Mesmas regras do cadastro (DoctorRegistrationValidator).
        RuleFor(r => r.Crm)
            .NotEmpty().WithMessage("O CRM é obrigatório")
            .Matches("^[0-9]+$").WithMessage("O CRM deve conter apenas números.")
            .MaximumLength(10).WithMessage("O CRM deve ter no máximo 10 dígitos.");

        RuleFor(r => r.CrmState)
            .NotEmpty().WithMessage("O estado do CRM é obrigatório")
            .Length(2).WithMessage("O estado do CRM deve ter exatamente 2 caracteres.")
            .Must(uf => States.Contains(uf.Trim().ToUpperInvariant())).WithMessage("O estado do CRM é inválido.");

        RuleFor(r => r.FullName)
            .MaximumLength(200).WithMessage("O nome deve ter no máximo 200 caracteres.");
    }
}