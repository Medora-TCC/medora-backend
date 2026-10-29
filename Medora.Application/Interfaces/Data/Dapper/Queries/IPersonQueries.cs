using Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPersonQueries
{
    Task<bool> IsCpfNationalittyRegisteredAlready(string cpf);

    Task<PersonalDataRow?> GetPersonalData(Guid userId);
}
