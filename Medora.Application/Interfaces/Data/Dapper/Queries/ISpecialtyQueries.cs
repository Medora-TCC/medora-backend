using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;
using Medora.Application.UseCases.Specialties.ListSpecialties;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface ISpecialtyQueries
{
    Task<IDictionary<string, long>> GetSpecialtiesIdsByNames(IEnumerable<string> names);
    Task<List<SpecialtyOutput>> ListSpecialties();

    Task<List<PublicSpecialtyItem>> GetMainSpecialties(Guid doctorId);

}
