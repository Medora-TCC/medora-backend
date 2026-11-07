using Medora.Application.UseCases.Rates.GetAverageRate;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IRateQueries
{
    Task<RatesAverageAndTotalResponse> GetRatesAverageAndTotalAsync(Guid userId);
}
