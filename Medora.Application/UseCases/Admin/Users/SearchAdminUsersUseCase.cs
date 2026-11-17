using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Admin.Users.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Users;

public class SearchAdminUsersUseCase(IAdminUserQueries adminUserQueries, TimeProvider timeProvider)
{
    private const int MaxPageSize = 100;

    private static readonly TimeSpan OnlineWindow = TimeSpan.FromMinutes(15);
    private static readonly string[] Roles = ["ADMIN", "DOCTOR", "PATIENT"];

    public Task<AdminUserPage> Execute(AdminUserFilter filter)
    {
        if (filter.Page < 1)
            throw new ArgumentException("A página deve ser maior que zero.");

        if (filter.PageSize is < 1 or > MaxPageSize)
            throw new ArgumentException($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");

        if (filter.Role is not null && !Roles.Contains(filter.Role))
            throw new ArgumentException("Perfil inválido.");

        if (filter.Search?.Length > 200)
            throw new ArgumentException("A busca pode ter no máximo 200 caracteres.");

        var onlineSince = timeProvider.GetUtcNow().UtcDateTime - OnlineWindow;
        return adminUserQueries.Search(filter, onlineSince);

    }
}