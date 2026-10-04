using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payments.PayAppointment;

/// <summary>
/// Pays an online appointment on behalf of the logged patient. The amount and the payer e-mail
/// come from the server, never from the client.
/// </summary>
public class PayAppointmentUseCase(
    IValidator<PayAppointmentInput> validator,
    CurrentPatientHelper currentPatient,
    IAppointmentRepository appointmentRepository,
    IUserQueries userQueries,
    AuthorizePaymentUseCase authorizePayment)
{
    public async Task PayAppointment(PayAppointmentInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var patientId = await currentPatient.ResolvePatientId(input.UserId);
        
        var appointment = await appointmentRepository.GetByIdAsync(input.AppointmentId);

        if (appointment is null || appointment.PatientId != patientId)
            throw new NotFoundException("Consulta não encontrada.");

        if (appointment.Type != AvailabilityType.Online)
            throw new ConflictException("Apenas teleconsultas são pagas pelo aplicativo.");

        if (appointment.Status != AppointmentStatus.Scheduled)
            throw new ConflictException("Esta consulta não está aguardando pagamento.");

        if (appointment.Price <= 0)
            throw new ConflictException("Esta consulta não tem valor definido.");

        var email = await userQueries.GetUserEmail(input.UserId.ToString())
            ?? throw new UnauthorizedAccessException();

        await authorizePayment.ExecuteAsync(
            appointment.Id,
            appointment.Price,
            input.Token,
            input.Installments,
            input.PaymentMethodId,
            email);
    }
}
