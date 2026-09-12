using System.Security.Claims;
using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

//todo adicionar authorize
[Authorize]
[ApiController]
[Route("api/telemedicine")]

public class TelemedicineController(OpenRoomUseCase openRoomUseCase, EnterRoomUseCase enterRoomUseCase) : ControllerBase
{

    private Guid CurrentUserId
    {
        get
        {
            var rawClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            //todo tirar isso aqui
            // Printa o valor específico recebido na NameIdentifier
            Console.WriteLine($"[DEBUG] NameIdentifier Claim Value: '{rawClaim}'");

            // Caso venha nulo/vazio, lista todas as claims disponíveis no terminal para diagnóstico
            if (string.IsNullOrEmpty(rawClaim))
            {
                Console.WriteLine("[DEBUG] All Claims present in User:");
                foreach (var claim in User.Claims)
                {
                    Console.WriteLine($"  - {claim.Type}: {claim.Value}");
                }
            }

            return Guid.TryParse(rawClaim, out var userId)
                ? userId
                : throw new InvalidOperationException($"Invalid user id: '{rawClaim}'");
        }
    }

    private string CurrentUserRole =>
        User.FindFirstValue(ClaimTypes.Role);
    
    [HttpPost("open-room")]
    public async Task<IActionResult> Open([FromBody] TelemedicineInput telemedicineInput)
    {
        await openRoomUseCase.Open(
            new TelemedicinePayload(
                telemedicineInput.MeetingCode,
                CurrentUserId,
                CurrentUserRole));
        
        return Ok();
    }

    [HttpPost("enter-room")]
    public async Task<IActionResult> Enter([FromBody] TelemedicineInput telemedicineInput)
    {
        await enterRoomUseCase.Enter(
            new TelemedicinePayload(
                telemedicineInput.MeetingCode,
                CurrentUserId,
                CurrentUserRole)
        );
        
        return Ok();

    }
}