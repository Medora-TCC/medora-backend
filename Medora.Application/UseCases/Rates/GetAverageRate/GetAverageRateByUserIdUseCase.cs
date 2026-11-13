using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.Rates.GetAverageRate;

public class GetAverageRateByUserIdUseCase(IRateQueries rateQueries)
{
    public async Task<RatesAverageAndTotalResponse> Execute(Guid userId)
    {

        var rates = await rateQueries.GetRatesAverageAndTotalAsync(userId);

        return rates;
    }
}
