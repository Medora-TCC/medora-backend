using FluentValidation;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Patients.GetPayments;

public class GetPatientPaymentsUseCase(
    IValidator<GetPatientPaymentsInput> validator,
    CurrentPatientHelper currentPatient,
    IPatientQueries patientQueries)
{
    public async Task<GetPatientPaymentsOutput> Execute(GetPatientPaymentsInput input)
    {
        await validator.ValidateAndThrowAsync(input);

        var patientId = await currentPatient.ResolvePatientId(input.UserId);

        var rows = await patientQueries.GetPayments(patientId, input.Page, input.PageSize);

        var items = rows.Select(ToOutput).ToList();

        return new GetPatientPaymentsOutput(items, input.Page, input.PageSize, rows.Count == 0 ? 0 : rows[0].TotalCount);
    }

    // o banco guarda em UTC sem fuso; a saída deixa isso explícito, como em Minhas Consultas
    private static PatientPaymentOutput ToOutput(PatientPaymentQuery row) =>
        new(
            row.PaymentId,
            row.AppointmentId,
            row.Amount,
            row.Status,
            row.Method,
            row.CardBrand,
            row.CardLastFour,
            row.Installments,
            new DateTimeOffset(row.CreatedAt, TimeSpan.Zero),
            row.RefundedAt is { } refundedAt ? new DateTimeOffset(refundedAt, TimeSpan.Zero) : null,
            new DateTimeOffset(row.AppointmentStartDateTime, TimeSpan.Zero),
            row.DoctorName,
            row.Specialty);
}
