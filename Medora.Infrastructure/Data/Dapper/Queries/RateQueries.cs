using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Rates.GetAverageRate;
using Medora.Application.UseCases.Rates.GetMyRatings;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class RateQueries(ISqlConnectionFactory connectionFactory) : IRateQueries
{
    public async Task<RatesAverageAndTotalResponse> GetRatesAverageAndTotalAsync(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
            SELECT COUNT(r.""{nameof(Rate.Id)}"")              AS ""{nameof(RatesAverageAndTotalResponse.Total)}"",
               ROUND(AVG(r.""{nameof(Rate.RatePoint)}""), 1) AS ""{nameof(RatesAverageAndTotalResponse.Average)}""
            FROM ""Rates"" r
            INNER JOIN ""Doctors"" d ON r.""{nameof(Rate.DoctorId)}"" = d.""{nameof(Doctor.Id)}""
            INNER JOIN ""People"" p ON p.""{nameof(Person.Id)}"" = d.""{nameof(Doctor.PersonId)}""
            INNER JOIN ""Users"" u ON u.""{nameof(User.Id)}"" = p.""{nameof(Person.UserId)}""
            WHERE p.""{nameof(Person.UserId)}"" = @UserId
            AND r.""{nameof(Rate.DeletedAt)}"" IS NULL";

        return await connection.QuerySingleAsync<RatesAverageAndTotalResponse>(sql, new { UserId = userId });
    }

    public async Task<IReadOnlyList<MyRatingOutput>> GetPatientRatesAsync(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
            SELECT r.""{nameof(Rate.DoctorId)}""  AS ""{nameof(MyRatingOutput.DoctorId)}"",
                   r.""{nameof(Rate.RatePoint)}"" AS ""{nameof(MyRatingOutput.RatePoint)}""
            FROM ""Rates"" r
            INNER JOIN ""Patients"" pa ON pa.""{nameof(Patient.Id)}"" = r.""{nameof(Rate.PatientId)}""
            INNER JOIN ""People"" p ON p.""{nameof(Person.Id)}"" = pa.""{nameof(Patient.PersonId)}""
            WHERE p.""{nameof(Person.UserId)}"" = @UserId
              AND r.""{nameof(Rate.DeletedAt)}"" IS NULL";

        return (await connection.QueryAsync<MyRatingOutput>(sql, new { UserId = userId })).AsList();
    }

}
