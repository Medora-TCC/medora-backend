using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;


[ApiController]
[Route("api/telemedicine")]

public class TelemedicineController(OpenRoomUseCase openRoomUseCase) : ControllerBase
{

    //todo adicionar authorize
    [HttpPost("open-room")]
    public async Task<IActionResult> Open([FromBody] TelemedicineInput telemedicineInput)
    {
        await openRoomUseCase.Open(telemedicineInput);
        return Ok();
    }
}