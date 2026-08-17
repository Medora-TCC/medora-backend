using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DoctorQueries(ISqlConnectionFactory connectionFactory) : IDoctorQueries
{
    public async Task<Guid?> GetDoctorIdByUserId(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           -- TODO (mudar?????? se mudarem o id??????): Doctors."Id" é varchar (DoctorConfiguration usa HasConversion<string>),
                           -- então o cast é o que permite o Dapper materializar em Guid.
                           SELECT d."Id"::uuid
                           FROM "Doctors" d
                           INNER JOIN "People" p ON p."Id" = d."PersonId" AND p."DeletedAt" IS NULL
                           WHERE p."UserId" = @UserId
                             AND d."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<Guid?>(sql, new { UserId = userId });
    }
}
