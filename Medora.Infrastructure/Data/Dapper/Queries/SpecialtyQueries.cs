using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;
using Medora.Application.UseCases.Specialties.ListSpecialties;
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

    public async Task<List<SpecialtyOutput>> ListSpecialties()
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @"
            SELECT ""Id"", ""Name""
            FROM ""Specialties""
            WHERE ""DeletedAt"" IS NULL
            ORDER BY ""Name""";

        var results = await connection.QueryAsync<SpecialtyOutput>(sql);
        return results.AsList();
    }

    public async Task<List<PublicSpecialtyItem>> GetMainSpecialties(Guid doctorId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT s.""{nameof(Specialty.Name)}""     AS ""{nameof(PublicSpecialtyItem.Name)}"",
               rd.""{nameof(RqeDoctor.RqeCode)}"" AS ""{nameof(PublicSpecialtyItem.Rqe)}"",
               rd.""{nameof(RqeDoctor.Priority)}"" AS ""{nameof(PublicSpecialtyItem.Priority)}""
        FROM ""RqeDoctors"" rd
        INNER JOIN ""Specialties"" s ON s.""{nameof(Specialty.Id)}"" = rd.""{nameof(RqeDoctor.SpecialtyId)}""
        WHERE rd.""{nameof(RqeDoctor.DoctorId)}"" = @DoctorId
          AND rd.""{nameof(RqeDoctor.Priority)}"" IS NOT NULL
          AND rd.""{nameof(RqeDoctor.DeletedAt)}"" IS NULL
        ORDER BY rd.""{nameof(RqeDoctor.Priority)}""";

        var result = await connection.QueryAsync<PublicSpecialtyItem>(sql, new { DoctorId = doctorId });
        return result.AsList();
    }
}
