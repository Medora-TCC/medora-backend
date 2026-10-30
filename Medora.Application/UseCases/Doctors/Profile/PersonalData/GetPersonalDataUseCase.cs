using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.PersonalData;

public class GetPersonalDataUseCase(IPersonQueries personQueries)
{
    public async Task<PersonalDataResponse> Execute(Guid userId)
    {
        var row = await personQueries.GetPersonalData(userId)
            ?? throw new NotFoundException("Dados pessoais não encontrados.");

        var foreigner = row.ForeignerBirthCountry is null
            ? null
            : new ForeignerData(
                row.ForeignerBirthCountry,
                row.ForeignerNaturalizationDate,
                row.ForeignerPassportNumber,
                row.ForeignerPassportIssuerCountry,
                row.ForeignerPassportIssueDate!.Value,
                row.ForeignerPassportExpirationDate!.Value);

        return new PersonalDataResponse(
            FullName: row.FullName,
            BirthDate: row.BirthDate,
            Sex: row.Sex,
            Nationality: row.Nationality,
            Cpf: row.Cpf,
            Email: row.Email,
            Phone: row.Phone,
            Phone2: row.Phone2,
            SocialName: row.SocialName,
            Gender: row.Gender,
            Race: row.Race,
            TimeZoneId: row.TimeZoneId,
            IsMotherUnknown: row.IsMotherUnknown,
            MothersName: row.MothersName,
            BirthCity: row.BirthCity,
            BirthState: row.BirthState,
            Rg: row.Rg,
            RgIssuer: row.RgIssuer,
            RgIssuerState: row.RgIssuerState,
            RgIssueDate: row.RgIssueDate,
            Foreigner: foreigner);
    }
}
