using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.ChooseRqe.GetRqesToChose.Dtos;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class RqesDoctorsQuery(ISqlConnectionFactory sqlConnectionFactory) : IRqesDoctorsQueries
{
    public record DoctorHeader(string FullName, string Email);
    public async Task<DoctorRqesOutput?> GetRqesToChoose(string userId)
    {
        var connection = sqlConnectionFactory.CreateConnection();

        const string sql = @$"
           SELECT p.""{nameof(Person.FullName)}"" AS ""{nameof(DoctorHeader.FullName)}"",
            u.""{nameof(User.Email)}""      AS ""{nameof(DoctorHeader.Email)}""
            FROM ""People"" p
            INNER JOIN ""Users"" u ON u.""{nameof(User.Id)}"" = p.""{nameof(Person.UserId)}""
            WHERE p.""{nameof(Person.UserId)}"" = @UserId;

             SELECT rd.""{nameof(RqeDoctor.SpecialtyId)}"",
                    s.""{nameof(Specialty.Name)}"" AS ""{nameof(RqeItem.SpecialtyName)}"",
                    rd.""{nameof(RqeDoctor.RqeCode)}"",
                    rd.""{nameof(RqeDoctor.Priority)}""
            FROM ""RqeDoctors"" rd
            INNER JOIN ""Specialties"" s ON s.""{nameof(Specialty.Id)}"" = rd.""{nameof(RqeDoctor.SpecialtyId)}""
            INNER JOIN ""Doctors"" d     ON d.""{nameof(Doctor.Id)}"" = rd.""{nameof(RqeDoctor.DoctorId)}""
            INNER JOIN ""People"" p      ON p.""{nameof(Person.Id)}"" = d.""{nameof(Doctor.PersonId)}""
            WHERE p.""{nameof(Person.UserId)}"" = @UserId
                AND rd.""{nameof(RqeDoctor.DeletedAt)}"" IS NULL
            ORDER BY rd.""{nameof(RqeDoctor.Priority)}"" NULLS LAST, s.""{nameof(Specialty.Name)}"";";

        using var multi = await connection.QueryMultipleAsync(sql, new { UserId = Guid.Parse(userId) });
        var header = await multi.ReadFirstOrDefaultAsync<DoctorHeader>();
        if (header is null) return null;

        var rqes = (await multi.ReadAsync<RqeItem>()).ToList();

        return new DoctorRqesOutput(header.FullName, header.Email, rqes);

    }
}

