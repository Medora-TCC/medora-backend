using Medora.Application.UseCases.Admin.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

[ApiController]
[Route("api/admin/dashboard")]
[Authorize(Policy = "Admin")]
public class AdminDashboardController(GetCredentialsOverviewUseCase getCredentialsOverview) : ControllerBase
{
    [HttpGet("credentials")]
    public async Task<ActionResult<CredentialsOverview>> GetCredentials() =>
        Ok(await getCredentialsOverview.Execute());
}