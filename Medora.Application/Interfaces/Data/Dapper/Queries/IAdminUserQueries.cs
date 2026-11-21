using Medora.Application.UseCases.Admin.Users.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IAdminUserQueries
{
    Task<AdminUserPage> Search(AdminUserFilter filter, DateTime onlineSince);
}