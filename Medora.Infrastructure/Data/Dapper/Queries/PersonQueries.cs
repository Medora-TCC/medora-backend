using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class PersonQueries(ISqlConnectionFactory connectionFactory) : IPersonQueries
{
    public async Task<bool> IsCpfNationalittyRegisteredAlready(string cpf, string nationality)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
                SELECT {nameof(Person.CPF)}
                FROM ""People"" 
                WHERE ""{nameof(Person.CPF)}"" = @Cpf AND ""{nameof(Person.Nationality)}"" = @Nationality";

        var result = await connection.QueryFirstOrDefaultAsync<int>(sql, new { Cpf = cpf, Nationality = nationality });
        return result >= 1;
    }
}
