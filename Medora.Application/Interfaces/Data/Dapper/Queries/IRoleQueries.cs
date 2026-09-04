using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IRoleQueries
{
    Task<Role?> GetByNameAsync(string name);
}
