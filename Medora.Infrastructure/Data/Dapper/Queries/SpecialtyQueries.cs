using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class SpecialtyQueries(ISqlConnectionFactory connectionFactory) : ISpecialtyQueries
{
    public async Task<long> GetSpecialtyIdByName(string name)
    {
        using var connection = connectionFactory.CreateConnection();


        const string sql = $"SELECT \"{nameof(Specialty.Id)}\" " +
            $"FROM \"Specialties\"  WHERE $\"{nameof(Specialty.Name)} = @Name";
        
        return await connection.QueryFirstAsync<long>(sql, new {Name = name});
    }
}
