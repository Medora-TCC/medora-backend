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

    }
}
