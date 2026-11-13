using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using Medora.Application.UseCases.MedicalRecords.GetByAppointment;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class PersonQueries(ISqlConnectionFactory connectionFactory) : IPersonQueries
{
    public async Task<bool> IsCpfNationalittyRegisteredAlready(string cpf)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT 1 
        FROM ""People"" 
        WHERE ""{nameof(Person.CPF)}"" = @Cpf";

        var result = await connection.QueryFirstOrDefaultAsync<int?>(sql, new { Cpf = cpf });

        return result.HasValue;
    }

    public async Task<PersonalDataRow?> GetPersonalData(Guid userId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT p.""{nameof(Person.FullName)}""        AS ""{nameof(PersonalDataRow.FullName)}"",
               p.""{nameof(Person.BirthDate)}""       AS ""{nameof(PersonalDataRow.BirthDate)}"",
               p.""{nameof(Person.Sex)}""             AS ""{nameof(PersonalDataRow.Sex)}"",
               p.""{nameof(Person.Nationality)}""     AS ""{nameof(PersonalDataRow.Nationality)}"",
               p.""{nameof(Person.CPF)}""             AS ""{nameof(PersonalDataRow.Cpf)}"",
               u.""{nameof(User.Email)}""             AS ""{nameof(PersonalDataRow.Email)}"",

               p.""{nameof(Person.Phone)}""           AS ""{nameof(PersonalDataRow.Phone)}"",
               p.""{nameof(Person.Phone2)}""          AS ""{nameof(PersonalDataRow.Phone2)}"",
               p.""{nameof(Person.SocialName)}""      AS ""{nameof(PersonalDataRow.SocialName)}"",
               p.""{nameof(Person.Gender)}""          AS ""{nameof(PersonalDataRow.Gender)}"",
               p.""{nameof(Person.Race)}""            AS ""{nameof(PersonalDataRow.Race)}"",
               p.""{nameof(Person.TimeZoneId)}""      AS ""{nameof(PersonalDataRow.TimeZoneId)}"",

               p.""{nameof(Person.IsMotherUnknown)}"" AS ""{nameof(PersonalDataRow.IsMotherUnknown)}"",
               p.""{nameof(Person.MothersName)}""     AS ""{nameof(PersonalDataRow.MothersName)}"",
               p.""{nameof(Person.BirthCity)}""       AS ""{nameof(PersonalDataRow.BirthCity)}"",
               p.""{nameof(Person.BirthState)}""      AS ""{nameof(PersonalDataRow.BirthState)}"",
               p.""{nameof(Person.RG)}""              AS ""{nameof(PersonalDataRow.Rg)}"",
               p.""{nameof(Person.RGIssuer)}""        AS ""{nameof(PersonalDataRow.RgIssuer)}"",
               p.""{nameof(Person.RGIssuerState)}""   AS ""{nameof(PersonalDataRow.RgIssuerState)}"",
               p.""{nameof(Person.RGIssueDate)}""     AS ""{nameof(PersonalDataRow.RgIssueDate)}"",

               f.""{nameof(Foreigner.BirthCountry)}""           AS ""{nameof(PersonalDataRow.ForeignerBirthCountry)}"",
               f.""{nameof(Foreigner.NaturalizationDate)}""     AS ""{nameof(PersonalDataRow.ForeignerNaturalizationDate)}"",
               f.""{nameof(Foreigner.PassportNumber)}""         AS ""{nameof(PersonalDataRow.ForeignerPassportNumber)}"",
               f.""{nameof(Foreigner.PassportIssuerCountry)}""  AS ""{nameof(PersonalDataRow.ForeignerPassportIssuerCountry)}"",
               f.""{nameof(Foreigner.PassportIssueDate)}""      AS ""{nameof(PersonalDataRow.ForeignerPassportIssueDate)}"",
               f.""{nameof(Foreigner.PassportExpirationDate)}"" AS ""{nameof(PersonalDataRow.ForeignerPassportExpirationDate)}""
        FROM ""People"" p
        INNER JOIN ""Users"" u ON u.""{nameof(User.Id)}"" = p.""{nameof(Person.UserId)}""
        LEFT JOIN ""Foreigners"" f
               ON f.""{nameof(Foreigner.PersonId)}"" = p.""{nameof(Person.Id)}""
              AND f.""{nameof(Foreigner.DeletedAt)}"" IS NULL
        WHERE p.""{nameof(Person.UserId)}"" = @UserId
          AND p.""{nameof(Person.DeletedAt)}"" IS NULL";

        return await connection.QueryFirstOrDefaultAsync<PersonalDataRow>(sql, new { UserId = userId });
    }

    public async Task<MedicalRecordPersonalData?> GetMedicalRecordPersonalData(long appointmentId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = $@"
        SELECT
            pa.""{nameof(Patient.Id)}""      AS ""{nameof(MedicalRecordPersonalData.Id)}"",
            pe.""{nameof(Person.FullName)}"" AS ""{nameof(MedicalRecordPersonalData.Name)}"",
            pe.""{nameof(Person.CPF)}""      AS ""{nameof(MedicalRecordPersonalData.Cpf)}"",
            pe.""{nameof(Person.BirthDate)}"" AS ""{nameof(MedicalRecordPersonalData.BirthDate)}"",
            pe.""{nameof(Person.Sex)}""      AS ""{nameof(MedicalRecordPersonalData.Sex)}""
        FROM ""Appointments"" ap
        INNER JOIN ""Patients"" pa ON pa.""{nameof(Patient.Id)}"" = ap.""{nameof(Appointment.PatientId)}""
        INNER JOIN ""People""  pe ON pe.""{nameof(Person.Id)}""  = pa.""{nameof(Patient.PersonId)}""
        WHERE ap.""{nameof(Appointment.Id)}"" = @AppointmentId
          AND pe.""{nameof(Person.DeletedAt)}"" IS NULL";

        return await connection.QueryFirstOrDefaultAsync<MedicalRecordPersonalData>(
            sql, new { AppointmentId = appointmentId });
    }
}