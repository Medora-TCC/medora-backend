using FluentValidation;

namespace Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;

public class ChangeAppointmentStatusInputValidator : AbstractValidator<ChangeAppointmentStatusInput>
{
    public ChangeAppointmentStatusInputValidator()
    {
        RuleFor(input => input.Change)
            .IsInEnum()
            .WithMessage("Mudança de status inválida.");

        RuleFor(input => input.AppointmentId)
            .GreaterThan(0)
            .WithMessage("Informe a consulta.");
    }
}
