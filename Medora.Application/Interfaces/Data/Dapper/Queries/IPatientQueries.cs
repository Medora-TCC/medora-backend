using Medora.Application.UseCases.Patients.GetPayments;
using Medora.Application.UseCases.Patients.GetProfile;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPatientQueries
{
    public Task<Guid?> GetPatientIdByUserId(Guid userId);

    public Task<PatientProfileOutput?> GetProfileByUserId(Guid userId);

    public Task<List<PatientPaymentQuery>> GetPayments(Guid patientId, int page, int pageSize);
}
