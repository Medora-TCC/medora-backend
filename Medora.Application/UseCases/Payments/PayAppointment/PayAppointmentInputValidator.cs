using FluentValidation;

namespace Medora.Application.UseCases.Payments.PayAppointment;

public class PayAppointmentInputValidator : AbstractValidator<PayAppointmentInput>
{
    public PayAppointmentInputValidator()
    {
        RuleFor(input => input.Token)
            .NotEmpty()
            .WithMessage("Informe o token do cartão.");

        RuleFor(input => input.PaymentMethodId)
            .NotEmpty()
            .WithMessage("Informe a bandeira do cartão.");

        RuleFor(input => input.Installments)
            .InclusiveBetween(1, 12)
            .WithMessage("O número de parcelas deve estar entre 1 e 12.");
    }
}
