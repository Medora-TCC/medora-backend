using FluentValidation;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;

namespace Medora.Application.UseCases.Doctors.Register;

public class DoctorRegistrationValidator : AbstractValidator<DoctorRegistration>
{
    public DoctorRegistrationValidator()
    {
        RuleFor(d => d.Password)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.")
            .Matches("[A-Z]").WithMessage("A senha deve conter pelo menos uma letra maiúscula.")
            .Matches("[a-z]").WithMessage("A senha deve conter pelo menos uma letra minúscula.")
            .Matches("[0-9]").WithMessage("A senha deve conter pelo menos um número.")
            .Matches("[^a-zA-Z0-9]").WithMessage("A senha deve conter pelo menos um caractere especial (ex: @, #, $, !).");

        RuleFor(d => d.Email)
            .NotEmpty().WithMessage("O e-mail é obrigatório.")
            .EmailAddress().WithMessage("O e-mail deve ser válido.");

        RuleFor(d => d.FullName)
            .NotEmpty().WithMessage("O nome completo é obrigatório.")
            .MaximumLength(200).WithMessage("O nome deve ter no máximo 200 caracteres.");

        RuleFor(d => d.Phone)
            .NotEmpty().WithMessage("O telefone é obrigatório.")
            .Matches(@"^\d{10,11}$").WithMessage("O telefone deve conter apenas números, com DDD (10 ou 11 dígitos).");

        RuleFor(d => d.BirthDate)
            .Must(birth => birth <= DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-18))
            .WithMessage("É necessário ter 18 anos ou mais para se cadastrar.");

        RuleFor(d => d.Sex).IsInEnum().WithMessage("Sexo inválido.");
        RuleFor(d => d.Race).IsInEnum().WithMessage("Raça/cor inválida.");

        RuleFor(d => d.Nationality)
            .NotEmpty().WithMessage("A nacionalidade é obrigatória.")
            .Matches("^[A-Z]{2}$").WithMessage("A nacionalidade deve ser o código do país com 2 letras (ex: BR, PT).");

        When(d => d.Nationality == "BR", () =>
        {
            RuleFor(d => d.Cpf)
                .NotEmpty().WithMessage("O CPF é obrigatório para brasileiros.");
        });

        When(d => d.Nationality != "BR", () =>
        {
            RuleFor(d => d.Foreigner)
                .NotNull().WithMessage("Os dados do passaporte são obrigatórios para estrangeiros.");

            When(d => d.Foreigner is not null, () =>
            {
                RuleFor(d => d.Foreigner!.BirthCountry)
                    .NotEmpty().WithMessage("O país de nascimento é obrigatório.");

                RuleFor(d => d.Foreigner!.PassportNumber)
                    .NotEmpty().WithMessage("O número do passaporte é obrigatório.");

                RuleFor(d => d.Foreigner!.PassportIssuerCountry)
                    .NotEmpty().WithMessage("O país emissor do passaporte é obrigatório.");

                RuleFor(d => d.Foreigner!.PassportIssueDate)
                    .Must(issue => issue <= DateOnly.FromDateTime(DateTime.UtcNow))
                    .WithMessage("A data de emissão do passaporte não pode estar no futuro.");

                RuleFor(d => d.Foreigner!.PassportExpirationDate)
                    .Must((d, expiration) => expiration > DateOnly.FromDateTime(DateTime.UtcNow)
                                             && expiration > d.Foreigner!.PassportIssueDate)
                    .WithMessage("O passaporte está vencido ou a validade é anterior à emissão.");
            });
        });

        RuleFor(d => d.CrmState)
            .NotEmpty().WithMessage("O estado do CRM é obrigatório")
            .Length(2).WithMessage("O estado do CRM deve ter exatamente 2 caracteres.");

        RuleFor(d => d.Crm)
            .NotEmpty().WithMessage("O CRM é obrigatório")
            .Matches("^[0-9]+$").WithMessage("O CRM deve conter apenas números.")
            .MaximumLength(10).WithMessage("O CRM deve ter no máximo 10 dígitos.");

        When(d => d.Address is not null, () =>
        {
            RuleFor(d => d.Address!.Street)
                .NotEmpty().WithMessage("A rua do endereço é obrigatória.")
                .MaximumLength(100).WithMessage("A rua deve ter no máximo 100 caracteres.");

            RuleFor(d => d.Address!.Number)
                .NotEmpty().WithMessage("O número do endereço é obrigatório.")
                .MaximumLength(8).WithMessage("O número deve ter no máximo 8 caracteres.");

            RuleFor(d => d.Address!.Neighborhood)
                .NotEmpty().WithMessage("O bairro do endereço é obrigatório.")
                .MaximumLength(100).WithMessage("O bairro deve ter no máximo 100 caracteres.");

            RuleFor(d => d.Address!.City)
                .NotEmpty().WithMessage("A cidade do endereço é obrigatória.")
                .MaximumLength(100).WithMessage("A cidade deve ter no máximo 100 caracteres.");

            RuleFor(d => d.Address!.State)
                .NotEmpty().WithMessage("O estado do endereço é obrigatório.")
                .Length(2).WithMessage("O estado do endereço deve ter exatamente 2 caracteres.");

            RuleFor(d => d.Address!.PostalCode)
                .NotEmpty().WithMessage("O CEP do endereço é obrigatório.")
                .MaximumLength(8).WithMessage("O CEP deve ter no máximo 8 caracteres.");

            RuleFor(d => d.Address!.Complement)
                .MaximumLength(100).WithMessage("O complemento deve ter no máximo 100 caracteres.");
        });

    }
}