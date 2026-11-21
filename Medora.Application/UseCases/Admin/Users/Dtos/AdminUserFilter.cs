using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Users.Dtos;

public record AdminUserFilter(string? Search, string? Role, bool? IsActive, bool OnlyOnline, int Page, int PageSize);
