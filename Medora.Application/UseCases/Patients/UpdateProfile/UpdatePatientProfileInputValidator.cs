using FluentValidation;

namespace Medora.Application.UseCases.Patients.UpdateProfile;

public class UpdatePatientProfileInputValidator : AbstractValidator<UpdatePatientProfileInput>
{
    // DDD + número, só dígitos (fixo tem 10, celular 11)
    private const string PhonePattern = @"^\d{10,11}$";

    public UpdatePatientProfileInputValidator()
    {
        RuleFor(input => input.FullName)
            .NotEmpty()
            .WithMessage("O nome é obrigatório.")
            .MaximumLength(200)
            .WithMessage("O nome deve ter no máximo 200 caracteres.");

        RuleFor(input => input.SocialName)
            .MaximumLength(200)
            .WithMessage("O nome social deve ter no máximo 200 caracteres.");

        RuleFor(input => input.Phone)
            .Matches(PhonePattern)
            .WithMessage("Telefone inválido. Informe DDD e número, só com dígitos.");

        RuleFor(input => input.Phone2)
            .Matches(PhonePattern)
            .When(input => !string.IsNullOrWhiteSpace(input.Phone2))
            .WithMessage("Segundo telefone inválido. Informe DDD e número, só com dígitos.");
    }
}
