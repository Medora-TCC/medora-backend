using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Admin.Dashboard;

public record CredentialsLadder
{
    public long Verified { get; init; }
    public long ReverificationPending { get; init; }
    public long SealSuspended { get; init; }
}