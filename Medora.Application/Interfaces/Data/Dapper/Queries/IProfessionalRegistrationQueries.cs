using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IProfessionalRegistrationQueries
{
    Task<bool> IsRegistrationAlreadyRegistered(string crm, string state);
}
