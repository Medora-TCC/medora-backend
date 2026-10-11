using Medora.Application.Interfaces.Data.Dapper.Queries;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Rates.GetAvaregeRate;

public class GetAverageRateByUserIdUseCase(IRateQueries rateQueries)
{
    public async Task<RatesAverageAndTotalResponse> Execute(Guid userId)
    {

        var rates = await rateQueries.GetRatesAverageAndTotalAsync(userId);

        return rates;
    }
}
