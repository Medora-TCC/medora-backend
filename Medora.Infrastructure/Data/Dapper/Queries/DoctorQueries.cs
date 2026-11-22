using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos;
using Medora.Application.UseCases.Doctors.GetDoctorDetail;
using Medora.Application.UseCases.Doctors.ListDoctors;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;
using Medora.Application.UseCases.Doctors.SearchNearby;
using Medora.Application.UseCases.Doctors.Verification;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class DoctorQueries(ISqlConnectionFactory connectionFactory) : IDoctorQueries
{
    public async Task<Guid?> GetDoctorIdByUserId(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT d."Id"
                           FROM "Doctors" d
                           INNER JOIN "People" p ON p."Id" = d."PersonId" AND p."DeletedAt" IS NULL
                           WHERE p."UserId" = @UserId
                             AND d."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<Guid?>(sql, new { UserId = userId });
    }

    public async Task<ContextDoctor?> GetContextDoctorByUserId(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT d."Id"         AS "DoctorId",
                           p."FullName"   AS "DoctorName",
                           p."TimeZoneId" AS "TimeZoneId",
                           d."Status" AS "Status",
                           d."VerificationDate" AS "VerificationDate"
                           FROM "Doctors" d
                           INNER JOIN "People" p ON p."Id" = d."PersonId" AND p."DeletedAt" IS NULL
                           WHERE p."UserId" = @UserId
                             AND d."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<ContextDoctor?>(sql, new { UserId = userId });
    }

    public async Task<IReadOnlyList<DoctorProximityQuery>> GetDoctorsNearby(
        double latitude,
        double longitude,
        double radiusMeters)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $"""
                           WITH search_point AS (
                               SELECT ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography AS location
                           )
                           SELECT d."Id" AS "DoctorId",
                                  p."FullName" AS "DoctorName",
                                  STRING_AGG(DISTINCT s."Name", ', ' ORDER BY s."Name") AS "Specialty",
                                  ST_Distance(a."Location", sp.location) AS "DistanceMeters",
                                  CONCAT_WS(', ',
                                      CONCAT_WS(' ', a."Street", a."Number"),
                                      a."Neighborhood",
                                      CONCAT_WS(' - ', a."City", a."State")) AS "AddressSummary",
                                  d."VerificationDate"
                           FROM "Addresses" a
                           CROSS JOIN search_point sp
                           INNER JOIN "Doctors" d
                               ON d."Id" = a."DoctorId"
                              AND d."DeletedAt" IS NULL
                              AND {PubliclyVisibleDoctor}
                           INNER JOIN "People" p
                               ON p."Id" = d."PersonId"
                              AND p."DeletedAt" IS NULL
                           LEFT JOIN "RqeDoctors" rd
                               ON rd."DoctorId" = d."Id"
                              AND rd."DeletedAt" IS NULL
                           LEFT JOIN "Specialties" s
                               ON s."Id" = rd."SpecialtyId"
                              AND s."DeletedAt" IS NULL
                           WHERE a."DeletedAt" IS NULL
                             AND a."Location" IS NOT NULL
                             AND ST_DWithin(a."Location", sp.location, @RadiusMeters)
                           GROUP BY d."Id",
                                    p."FullName",
                                    a."Location",
                                    sp.location,
                                    a."Street",
                                    a."Number",
                                    a."Neighborhood",
                                    a."City",
                                    a."State",
                                    d."VerificationDate"
                           ORDER BY "DistanceMeters"
                           LIMIT @MaxResults;
                           """;

        var results = await connection.QueryAsync<DoctorProximityQuery>(sql, new
        {
            Latitude = latitude,
            Longitude = longitude,
            RadiusMeters = radiusMeters,
            ApprovedStatus = (int)DoctorStatus.Approved,
            MaxResults = 50
        });

        return results.AsList();
    }

    // Mesma regra de CredentialVerification.IsPubliclyVisible: aprovado e verificado ao menos uma vez.
    // O selo suspenso não entra aqui, porque o médico continua na busca.
    private const string PubliclyVisibleDoctor = """
                                                 d."Status" = @ApprovedStatus AND d."VerificationDate" IS NOT NULL
                                                 """;

    public async Task<DoctorVerificationState?> GetVerificationState(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = """
                           SELECT d."Status", d."VerificationDate"
                           FROM "Doctors" d
                           WHERE d."Id" = @DoctorId
                             AND d."DeletedAt" IS NULL
                           """;

        return await connection.QueryFirstOrDefaultAsync<DoctorVerificationState>(sql, new { DoctorId = doctorId });
    }

    // Regras de disponibilidade ainda vigentes; base do presencial/online da listagem e do detalhe
    private const string ActiveRulesCte = """
                                          active_rules AS (
                                              SELECT ds."DoctorId", ds."Type"
                                              FROM "DoctorSchedules" ds
                                              WHERE ds."RuleType" = 'Available'
                                                AND ds."DeletedAt" IS NULL
                                                AND (ds."SpecificDate" >= CURRENT_DATE
                                                     OR (ds."SpecificDate" IS NULL
                                                         AND (ds."RecurrenceEndDate" IS NULL OR ds."RecurrenceEndDate" >= CURRENT_DATE)))
                                          )
                                          """;

    public async Task<List<DoctorListItemQuery>> ListDoctors(double? latitude, double? longitude, int maxResults)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $"""
                           WITH {ActiveRulesCte}
                           SELECT d."Id" AS "DoctorId",
                                  p."FullName" AS "DoctorName",
                                  (SELECT STRING_AGG(DISTINCT s."Name", ', ' ORDER BY s."Name")
                                   FROM "RqeDoctors" rd
                                   INNER JOIN "Specialties" s
                                       ON s."Id" = rd."SpecialtyId"
                                      AND s."DeletedAt" IS NULL
                                   WHERE rd."DoctorId" = d."Id"
                                     AND rd."DeletedAt" IS NULL) AS "Specialties",
                                  a."City",
                                  a."State",
                                  EXISTS (SELECT 1 FROM active_rules r
                                          WHERE r."DoctorId" = d."Id"
                                            AND r."Type" IN ('InPerson', 'Any')) AS "InPerson",
                                  EXISTS (SELECT 1 FROM active_rules r
                                          WHERE r."DoctorId" = d."Id"
                                            AND r."Type" IN ('Online', 'Any')) AS "Online",
                                  ST_Distance(a."Location",
                                      ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography) AS "DistanceMeters",
                                  d."TeleconsultationPrice",
                                  ratings."RatingAverage",
                                  ratings."RatingCount",
                                  EXISTS (SELECT 1 FROM "ProfilePhotos" ph
                                          WHERE ph."UserId" = p."UserId") AS "HasPhoto",
                                  (SELECT (EXTRACT(EPOCH FROM ph."UpdatedAt") * 1000)::bigint
                                   FROM "ProfilePhotos" ph
                                   WHERE ph."UserId" = p."UserId"
                                   LIMIT 1) AS "PhotoVersion",
                                  d."VerificationDate"
                           FROM "Doctors" d
                           INNER JOIN "People" p
                               ON p."Id" = d."PersonId"
                              AND p."DeletedAt" IS NULL
                           LEFT JOIN "Addresses" a
                               ON a."DoctorId" = d."Id"
                              AND a."DeletedAt" IS NULL
                           LEFT JOIN LATERAL (
                               SELECT ROUND(AVG(rt."RatePoint"), 1) AS "RatingAverage",
                                      COUNT(*) AS "RatingCount"
                               FROM "Rates" rt
                               WHERE rt."DoctorId" = d."Id"
                                 AND rt."DeletedAt" IS NULL
                           ) ratings ON TRUE
                           WHERE d."DeletedAt" IS NULL
                             AND {PubliclyVisibleDoctor}
                           ORDER BY "DistanceMeters" NULLS LAST, p."FullName"
                           LIMIT @MaxResults;
                           """;

        var results = await connection.QueryAsync<DoctorListItemQuery>(sql, new
        {
            Latitude = latitude,
            Longitude = longitude,
            ApprovedStatus = (int)DoctorStatus.Approved,
            MaxResults = maxResults
        });

        return results.AsList();
    }

    public async Task<DoctorDetailQuery?> GetDoctorDetail(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $"""
                           WITH {ActiveRulesCte}
                           SELECT d."Id" AS "DoctorId",
                                  p."FullName" AS "DoctorName",
                                  (SELECT STRING_AGG(DISTINCT s."Name", ', ' ORDER BY s."Name")
                                   FROM "RqeDoctors" rd
                                   INNER JOIN "Specialties" s
                                       ON s."Id" = rd."SpecialtyId"
                                      AND s."DeletedAt" IS NULL
                                   WHERE rd."DoctorId" = d."Id"
                                     AND rd."DeletedAt" IS NULL) AS "Specialties",
                                  a."Street",
                                  a."Number",
                                  a."Neighborhood",
                                  a."City",
                                  a."State",
                                  a."PostalCode",
                                  a."Complement",
                                  EXISTS (SELECT 1 FROM active_rules r
                                          WHERE r."DoctorId" = d."Id"
                                            AND r."Type" IN ('InPerson', 'Any')) AS "InPerson",
                                  EXISTS (SELECT 1 FROM active_rules r
                                          WHERE r."DoctorId" = d."Id"
                                            AND r."Type" IN ('Online', 'Any')) AS "Online",
                                  (SELECT COUNT(*)
                                   FROM "Appointments" ap
                                   WHERE ap."DoctorId" = d."Id"
                                     AND ap."Status" = 'Completed'
                                     AND ap."DeletedAt" IS NULL) AS "TotalConsultations",
                                  d."TeleconsultationPrice",
                                  ratings."RatingAverage",
                                  ratings."RatingCount",
                                  EXISTS (SELECT 1 FROM "ProfilePhotos" ph
                                          WHERE ph."UserId" = p."UserId") AS "HasPhoto",
                                  (SELECT (EXTRACT(EPOCH FROM ph."UpdatedAt") * 1000)::bigint
                                   FROM "ProfilePhotos" ph
                                   WHERE ph."UserId" = p."UserId"
                                   LIMIT 1) AS "PhotoVersion",
                                  d."VerificationDate"
                           FROM "Doctors" d
                           INNER JOIN "People" p
                               ON p."Id" = d."PersonId"
                              AND p."DeletedAt" IS NULL
                           LEFT JOIN "Addresses" a
                               ON a."DoctorId" = d."Id"
                              AND a."DeletedAt" IS NULL
                           LEFT JOIN LATERAL (
                               SELECT ROUND(AVG(rt."RatePoint"), 1) AS "RatingAverage",
                                      COUNT(*) AS "RatingCount"
                               FROM "Rates" rt
                               WHERE rt."DoctorId" = d."Id"
                                 AND rt."DeletedAt" IS NULL
                           ) ratings ON TRUE
                           WHERE d."Id" = @DoctorId
                             AND d."DeletedAt" IS NULL
                             AND {PubliclyVisibleDoctor};
                           """;

        return await connection.QueryFirstOrDefaultAsync<DoctorDetailQuery>(sql, new
        {
            DoctorId = doctorId,
            ApprovedStatus = (int)DoctorStatus.Approved
        });
    }

    public async Task<List<ProfessionalRegistrationItem>> GetProfessionalRegistrations(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT pr.""{nameof(ProfessionalRegistration.Id)}""            AS ""{nameof(ProfessionalRegistrationItem.Id)}"",
               pr.""{nameof(ProfessionalRegistration.CouncilType)}""   AS ""{nameof(ProfessionalRegistrationItem.CouncilType)}"",
               pr.""{nameof(ProfessionalRegistration.CouncilNumber)}"" AS ""{nameof(ProfessionalRegistrationItem.CouncilNumber)}"",
               pr.""{nameof(ProfessionalRegistration.CouncilState)}""  AS ""{nameof(ProfessionalRegistrationItem.CouncilState)}""
        FROM ""ProfessionalRegistrations"" pr
        JOIN ""Doctors"" d ON d.""{nameof(Doctor.Id)}"" = pr.""{nameof(ProfessionalRegistration.DoctorId)}""
        WHERE pr.""{nameof(ProfessionalRegistration.DoctorId)}"" = @DoctorId
          AND d.""{nameof(Doctor.Status)}"" <> 2
          AND pr.""{nameof(ProfessionalRegistration.DeletedAt)}"" IS NULL
        ORDER BY pr.""{nameof(ProfessionalRegistration.Id)}""";

        var result = await connection.QueryAsync<ProfessionalRegistrationItem>(sql, new { DoctorId = doctorId });
        return result.AsList();
    }

    public async Task<PublicProfileResponse> GetPublicProfile(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT d.""{nameof(Doctor.Bio)}""       AS ""{nameof(AboutRow.Bio)}"",
               d.""{nameof(Doctor.Languages)}"" AS ""{nameof(AboutRow.Languages)}""
        FROM ""Doctors"" d
        WHERE d.""{nameof(Doctor.Id)}"" = @DoctorId;

        SELECT e.""{nameof(DoctorEducation.Id)}""          AS ""{nameof(EducationItem.Id)}"",
               e.""{nameof(DoctorEducation.Type)}""        AS ""{nameof(EducationItem.Type)}"",
               e.""{nameof(DoctorEducation.Institution)}"" AS ""{nameof(EducationItem.Institution)}"",
               e.""{nameof(DoctorEducation.Course)}""      AS ""{nameof(EducationItem.Course)}"",
               e.""{nameof(DoctorEducation.StartDate)}""   AS ""{nameof(EducationItem.StartDate)}"",
               e.""{nameof(DoctorEducation.EndDate)}""     AS ""{nameof(EducationItem.EndDate)}""
        FROM ""DoctorEducations"" e
        WHERE e.""{nameof(DoctorEducation.DoctorId)}"" = @DoctorId
          AND e.""{nameof(DoctorEducation.DeletedAt)}"" IS NULL
        ORDER BY e.""{nameof(DoctorEducation.EndDate)}"" DESC NULLS FIRST,
                 e.""{nameof(DoctorEducation.StartDate)}"" DESC;

        SELECT x.""{nameof(DoctorExperience.Id)}""           AS ""{nameof(ExperienceItem.Id)}"",
               x.""{nameof(DoctorExperience.Position)}""     AS ""{nameof(ExperienceItem.Position)}"",
               x.""{nameof(DoctorExperience.Organization)}"" AS ""{nameof(ExperienceItem.Organization)}"",
               x.""{nameof(DoctorExperience.Location)}""     AS ""{nameof(ExperienceItem.Location)}"",
               x.""{nameof(DoctorExperience.StartDate)}""    AS ""{nameof(ExperienceItem.StartDate)}"",
               x.""{nameof(DoctorExperience.EndDate)}""      AS ""{nameof(ExperienceItem.EndDate)}"",
               x.""{nameof(DoctorExperience.Description)}""  AS ""{nameof(ExperienceItem.Description)}""
        FROM ""DoctorExperiences"" x
        WHERE x.""{nameof(DoctorExperience.DoctorId)}"" = @DoctorId
          AND x.""{nameof(DoctorExperience.DeletedAt)}"" IS NULL
        ORDER BY x.""{nameof(DoctorExperience.EndDate)}"" DESC NULLS FIRST,
                 x.""{nameof(DoctorExperience.StartDate)}"" DESC;";

        using var multi = await connection.QueryMultipleAsync(sql, new { DoctorId = doctorId });

        var about = await multi.ReadFirstOrDefaultAsync<AboutRow>() ?? new AboutRow();
        var educations = (await multi.ReadAsync<EducationItem>()).ToList();
        var experiences = (await multi.ReadAsync<ExperienceItem>()).ToList();

        return new PublicProfileResponse(about.Bio, about.Languages, educations, experiences);
    }

    public async Task<PublicDoctorHeader?> GetPublicDoctorHeader(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT d.""{nameof(Doctor.Id)}""                    AS ""{nameof(PublicDoctorHeader.DoctorId)}"",
               p.""{nameof(Person.UserId)}""                AS ""{nameof(PublicDoctorHeader.UserId)}"",
               p.""{nameof(Person.FullName)}""              AS ""{nameof(PublicDoctorHeader.FullName)}"",
               d.""{nameof(Doctor.Status)}""                AS ""{nameof(PublicDoctorHeader.Status)}"",
               d.""{nameof(Doctor.TeleconsultationPrice)}"" AS ""{nameof(PublicDoctorHeader.TeleconsultationPrice)}"",
               d.""{nameof(Doctor.VerificationDate)}""      AS ""{nameof(PublicDoctorHeader.VerificationDate)}""
        FROM ""Doctors"" d
        INNER JOIN ""People"" p ON p.""{nameof(Person.Id)}"" = d.""{nameof(Doctor.PersonId)}""
        WHERE d.""{nameof(Doctor.Id)}"" = @DoctorId
          AND d.""{nameof(Doctor.DeletedAt)}"" IS NULL
          AND p.""{nameof(Person.DeletedAt)}"" IS NULL";

        return await connection.QueryFirstOrDefaultAsync<PublicDoctorHeader>(sql, new { DoctorId = doctorId });
    }

    public async Task<List<AvailabilityType>> GetAvailableModalities(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT DISTINCT s.""{nameof(DoctorSchedule.Type)}""
        FROM ""DoctorSchedules"" s
        WHERE s.""{nameof(DoctorSchedule.DoctorId)}"" = @DoctorId
          AND s.""{nameof(DoctorSchedule.DeletedAt)}"" IS NULL";

        var result = await connection.QueryAsync<string>(sql, new { DoctorId = doctorId });
        return result.Select(Enum.Parse<AvailabilityType>).ToList();
    }

    public async Task<PublicAddressItem?> GetDoctorAddress(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT a.""{nameof(Address.Street)}""       AS ""{nameof(PublicAddressItem.Street)}"",
               a.""{nameof(Address.Number)}""       AS ""{nameof(PublicAddressItem.Number)}"",
               a.""{nameof(Address.Complement)}""   AS ""{nameof(PublicAddressItem.Complement)}"",
               a.""{nameof(Address.Neighborhood)}"" AS ""{nameof(PublicAddressItem.Neighborhood)}"",
               a.""{nameof(Address.City)}""         AS ""{nameof(PublicAddressItem.City)}"",
               a.""{nameof(Address.State)}""        AS ""{nameof(PublicAddressItem.State)}"",
               a.""{nameof(Address.PostalCode)}""   AS ""{nameof(PublicAddressItem.PostalCode)}"",
               ST_Y(a.""{nameof(Address.Location)}""::geometry) AS ""{nameof(PublicAddressItem.Latitude)}"",
               ST_X(a.""{nameof(Address.Location)}""::geometry) AS ""{nameof(PublicAddressItem.Longitude)}""
        FROM ""Addresses"" a
        WHERE a.""{nameof(Address.DoctorId)}"" = @DoctorId
          AND a.""{nameof(Address.DeletedAt)}"" IS NULL
        ORDER BY a.""{nameof(Address.Id)}""
        LIMIT 1";

        return await connection.QueryFirstOrDefaultAsync<PublicAddressItem>(sql, new { DoctorId = doctorId });
    }
}
