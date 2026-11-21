using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Users.Dtos;

public record AdminUserSummary
{
    public long Total { get; init; }
    public long Active { get; init; }
    public long Inactive { get; init; }
    public long Doctors { get; init; }
    public long OnlineNow { get; init; }
}