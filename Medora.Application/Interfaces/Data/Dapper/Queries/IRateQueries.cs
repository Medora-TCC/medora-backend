using Medora.Application.UseCases.Rates.GetAverageRate;
using Medora.Application.UseCases.Rates.GetMyRatings;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IRateQueries
{
    Task<RatesAverageAndTotalResponse> GetRatesAverageAndTotalAsync(Guid userId);

    Task<IReadOnlyList<MyRatingOutput>> GetPatientRatesAsync(Guid userId);
}
