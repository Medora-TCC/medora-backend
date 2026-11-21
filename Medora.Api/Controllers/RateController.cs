using Medora.Application.UseCases.Rates.GetAverageRate;
using Medora.Application.UseCases.Rates.GetMyRatings;
using Medora.Application.UseCases.Rates.RateUpdateOrRegister;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;


namespace Medora.Api.Controllers;


[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public class RateController(
    UpdateOrRegisterRateUseCase updateOrRegisterRateUseCase,
    GetAverageRateByUserIdUseCase rateByUserId,
    GetMyRatingsUseCase getMyRatingsUseCase) : ControllerBase
{
    [HttpGet("me/ratings")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(typeof(IReadOnlyList<MyRatingOutput>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRatings()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await getMyRatingsUseCase.Execute(Guid.Parse(userId)));
    }

    [HttpPut("me/ratings/{doctorId:guid}")]
    [Authorize(Policy = "Patient")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RateDoctor(Guid doctorId, [FromBody] RateDoctorRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        await updateOrRegisterRateUseCase.Execute(Guid.Parse(userId), doctorId, request.RatePoint);

        return NoContent();
    }

    [HttpGet("doctorRate")]
    [Authorize(Policy = "Doctor")]
    [ProducesResponseType(typeof(RatesAverageAndTotalResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRateDoctorByIds()
    {

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

        return Ok(await rateByUserId.Execute(Guid.Parse(userId)));
    }
}
