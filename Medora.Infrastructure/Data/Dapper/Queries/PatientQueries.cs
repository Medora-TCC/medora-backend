using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class PatientQueries(ISqlConnectionFactory connectionFactory) : IPatientQueries
{
    public async Task<Guid?> GetPatientIdByUserId(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT pa."Id"
                           FROM "Patients" pa
                           INNER JOIN "People" pe ON pe."Id" = pa."PersonId" AND pe."DeletedAt" IS NULL
                           WHERE pe."UserId" = @UserId
                             AND pa."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<Guid?>(sql, new { UserId = userId });
    }
}
