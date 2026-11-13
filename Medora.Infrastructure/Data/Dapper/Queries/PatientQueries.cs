using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Patients.GetPayments;
using Medora.Application.UseCases.Patients.GetProfile;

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

    public async Task<PatientProfileOutput?> GetProfileByUserId(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT pa."Id" AS "PatientId",
                                  pe."FullName",
                                  pe."SocialName",
                                  u."Email",
                                  pe."CPF" AS "Cpf",
                                  pe."BirthDate",
                                  pe."Phone",
                                  pe."Phone2",
                                  pa."CnsNumber",
                                  pa."CreatedAt" AS "MemberSince",
                                  EXISTS (SELECT 1 FROM "ProfilePhotos" ph WHERE ph."UserId" = pe."UserId") AS "HasPhoto"
                           FROM "Patients" pa
                           INNER JOIN "People" pe ON pe."Id" = pa."PersonId" AND pe."DeletedAt" IS NULL
                           INNER JOIN "Users" u ON u."Id" = pe."UserId"
                           WHERE pe."UserId" = @UserId
                             AND pa."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<PatientProfileOutput>(sql, new { UserId = userId });
    }

    public async Task<List<PatientPaymentQuery>> GetPayments(Guid patientId, int page, int pageSize)
    {
        using var connection = connectionFactory.CreateConnection();

        // uma consulta pode ter mais de um pagamento (tentativa recusada e depois aprovada): lista todos
        const string sql = """
                           SELECT pay."Id" AS "PaymentId",
                                  pay."AppointmentId",
                                  pay."Amount",
                                  pay."Status",
                                  pay."Method",
                                  pay."CardBrand",
                                  pay."CardLastFour",
                                  pay."Installments",
                                  pay."CreatedAt",
                                  pay."RefundedAt",
                                  a."StartDateTime" AS "AppointmentStartDateTime",
                                  dp."FullName" AS "DoctorName",
                                  (SELECT STRING_AGG(s."Name", ', ' ORDER BY s."Name")
                                   FROM "RqeDoctors" rd
                                   INNER JOIN "Specialties" s ON s."Id" = rd."SpecialtyId" AND s."DeletedAt" IS NULL
                                   WHERE rd."DoctorId" = d."Id"
                                     AND rd."DeletedAt" IS NULL) AS "Specialty",
                                  COUNT(*) OVER() AS "TotalCount"
                           FROM "Payments" pay
                           INNER JOIN "Appointments" a ON a."Id" = pay."AppointmentId" AND a."DeletedAt" IS NULL
                           INNER JOIN "Doctors" d ON d."Id" = a."DoctorId"
                           INNER JOIN "People" dp ON dp."Id" = d."PersonId"
                           WHERE a."PatientId" = @PatientId
                             AND pay."DeletedAt" IS NULL
                           ORDER BY pay."CreatedAt" DESC, pay."Id" DESC
                           LIMIT @PageSize OFFSET @Offset
                           """;

        var result = await connection.QueryAsync<PatientPaymentQuery>(
            sql,
            new { PatientId = patientId, PageSize = pageSize, Offset = (page - 1) * pageSize });

        return [.. result];
    }
}
