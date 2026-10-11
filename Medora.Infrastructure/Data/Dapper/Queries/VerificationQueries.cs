using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class VerificationQueries(ISqlConnectionFactory connectionFactory) : IVerificationQueries
{
    public async Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(
        int batchSize,
        DateTime cutoffDate,
        DateTime staleCutoff,
        DateTime now, 
        CancellationToken ct)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           WITH cte AS (
                               SELECT "Id"
                               FROM "Doctor"
                               WHERE "VerificationDate" < @CutoffDate
                                   AND (
                                       "VerificationStatus" <> @Pending
                                       OR ("VerificationStatus" = @Pending AND "LastQueuedVerificationAt" < @StaleCutoff)
                                   )
                               ORDER BY "VerificationDate"
                               LIMIT @Batch_size
                               FOR UPDATE SKIP LOCKED
                           )
                           UPDATE "Doctor" 
                           SET "VerificationStatus" = @Pending, 
                               "LastQueuedVerificationAt" = @Now
                           FROM cte
                           WHERE "Doctor"."Id" = cte."Id"
                           RETURNING "Doctor"."Id" AS "Value";
                           """;

        var parameters = new
        {
            Batch_size = batchSize,
            CutoffDate = cutoffDate,
            Pending = "Pending", // TODO: Alterar quando tiver o enum
            StaleCutoff = staleCutoff,
            Now = now
        };

        var updatedIds =
            await connection.QueryAsync<Guid>(new CommandDefinition(sql, parameters, cancellationToken: ct));

        return updatedIds.ToList();
    }
}