using Medora.Application.UseCases.Doctors.Profile.PersonalData.Dtos;
using System;
using System.Collections.Generic;
using System.Text;
using Medora.Application.UseCases.MedicalRecords.GetByAppointment;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPersonQueries
{
    Task<bool> IsCpfNationalittyRegisteredAlready(string cpf);

    Task<PersonalDataRow?> GetPersonalData(Guid userId);

    Task<MedicalRecordPersonalData?> GetMedicalRecordPersonalData(long appointmentId);
}
