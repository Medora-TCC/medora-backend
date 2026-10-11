using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Rates.GetAvaregeRate;
using Medora.Domain.Models;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class RateQueries(ConnectionFactory connectionFactory) : IRateQueries
{
    public async Task<RatesAverageAndTotalResponse> GetRatesAverageAndTotalAsync()
    {
        var connection = await connectionFactory.CreateConnectionAsync();

        const string sql = $@"
            SELECT COUNT({nameof(Rate.Id)}";

    }
}
