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
    private record SpecialtyMappingDto(long Id, string Name);
    public async Task<IDictionary<string, long>> GetSpecialtiesIdsByNames(IEnumerable<string> names)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @"
            SELECT ""Id"", ""Name"" 
            FROM ""Specialties"" 
            WHERE TRIM(""Name"") ILIKE ANY(@Names)";

        var results = await connection.QueryAsync<SpecialtyMappingDto>(sql, new { Names = names.ToArray() });
        return results.ToDictionary(x => x.Name, x => x.Id);
    }
}
