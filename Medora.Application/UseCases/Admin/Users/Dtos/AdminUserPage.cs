using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Users.Dtos;

public record AdminUserPage(IReadOnlyList<AdminUserItem> Items, long Total, AdminUserSummary Summary);