namespace Medora.Application.UseCases.Patients.GetPayments;

public record GetPatientPaymentsInput(Guid UserId, int Page = 1, int PageSize = 20);
