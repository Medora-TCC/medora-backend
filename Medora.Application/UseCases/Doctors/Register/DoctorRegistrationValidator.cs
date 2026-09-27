using FluentValidation;
using Medora.Application.UseCases.Doctors.Register.RegistrationsDtos;
using System;
using System.Collections.Generic;
using System.Text;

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
        
        RuleFor(d => d.CrmState)
            .NotEmpty().WithMessage("O estado do CRM é obrigatório")
            .Length(2).WithMessage("O estado do CRM deve ter exatamente 2 caracteres.");

        RuleFor(d => d.Crm)
            .NotEmpty().WithMessage("O CRM é obrigatório")
            .Matches("^[0-9]+$").WithMessage("O CRM deve conter apenas números.");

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
