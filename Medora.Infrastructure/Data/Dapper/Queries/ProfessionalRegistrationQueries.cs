using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Medora.Infrastructure.Data.Dapper.Queries;

internal class ProfessionalRegistrationQueries
    (ISqlConnectionFactory connectionFactory) : IProfessionalRegistrationQueries
{
    public async Task<bool> IsRegistrationAlreadyRegistered(string crm, string state)
    {
        using var connection = connectionFactory.CreateConnection();
        string sql = @"
        SELECT 1 
        FROM ""ProfessionalRegistrations"" 
        WHERE ""CouncilNumber"" = @Crm 
          AND ""CouncilState"" = @State 
          AND ""CouncilType"" = 'CRM'
        LIMIT 1;";
        var result = await connection.QueryFirstOrDefaultAsync<int>(sql, new { Crm = crm, State = state });

        return result == 1;
    }
}
