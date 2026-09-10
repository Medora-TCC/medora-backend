using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Patients.Register.Dtos;

public class RegisterPatientValidator : AbstractValidator<RegisterPatient>
{
    public RegisterPatientValidator()
    {
        RuleFor(p => p.Password)
            .NotEmpty().WithMessage("A senha é obrigatória.")
            .MinimumLength(8).WithMessage("A senha deve ter no mínimo 8 caracteres.")
            .Matches("[A-Z]").WithMessage("A senha deve conter pelo menos uma letra maiúscula.")
            .Matches("[a-z]").WithMessage("A senha deve conter pelo menos uma letra minúscula.")
            .Matches("[0-9]").WithMessage("A senha deve conter pelo menos um número.")
            .Matches("[^a-zA-Z0-9]").WithMessage("A senha deve conter pelo menos um caractere especial (ex: @, #, $, !).");

        RuleFor(p => p.Email)
            .NotEmpty().WithMessage("O e-mail é obrigatório.")
            .EmailAddress().WithMessage("O e-mail deve ser válido.");
    }
}
