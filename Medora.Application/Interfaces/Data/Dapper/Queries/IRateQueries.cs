using Medora.Application.UseCases.Rates.GetAvaregeRate;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IRateQueries
{
    Task<RatesAverageAndTotalResponse> GetRatesAverageAndTotalAsync(Guid userId);
}
