using FluentValidation;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Appointments.ScheduleAppointment;

public class ScheduleAppointmentInputValidator : AbstractValidator<ScheduleAppointmentInput>
{
    public ScheduleAppointmentInputValidator()
    {
        RuleFor(input => input.DoctorId)
            .NotEmpty()
            .WithMessage("Informe o médico da consulta.");

        RuleFor(input => input.Type)
            .IsInEnum()
            .WithMessage("Tipo de consulta inválido.")
            .NotEqual(AvailabilityType.Any)
            .WithMessage("Escolha se a consulta é presencial ou online.");
    }
}
