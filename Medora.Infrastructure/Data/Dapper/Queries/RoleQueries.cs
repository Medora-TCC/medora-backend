using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Auth.Queries;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class RoleQueries(ISqlConnectionFactory connectionFactory) : IRoleQueries
{

    public async Task<Role?> GetByNameAsync(string name)
    {

        using var connection = connectionFactory.CreateConnection();

        const string sql = @"
        SELECT ""Id"", ""Name"", ""CreatedAt"", ""UpdatedAt"", ""DeletedAt""
        FROM ""Roles"" 
        WHERE ""Name"" = @Name 
          AND ""DeletedAt"" IS NULL";

        var normalizedName = name.Trim().ToUpperInvariant();

        return await connection.QueryFirstOrDefaultAsync<Role>(sql, new { Name = normalizedName });
    }
}
