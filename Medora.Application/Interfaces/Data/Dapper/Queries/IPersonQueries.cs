using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPersonQueries
{
    Task<bool> IsCpfNationalittyRegisteredAlready(string cpf, string nationality);
}
