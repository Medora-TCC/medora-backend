using System.Security.Claims;
using Medora.Application.UseCases.Telemedicine;
using Medora.Application.UseCases.Telemedicine.Room;
using Medora.Infrastructure.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Medora.Api.Controllers;

//todo adicionar authorize
[Authorize]
[ApiController]
[Route("api/telemedicine")]

public class TelemedicineController(TeleAppointmentHub teleAppointmentHub) : ControllerBase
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
    
    
    [HttpPost("join-room")]
    public async Task<IActionResult> Join([FromBody] TelemedicineInput telemedicineInput)
    {
        await teleAppointmentHub.JoinRoomAsync(
            new TelemedicinePayload(
                telemedicineInput.MeetingCode,
                CurrentUserId,
                CurrentUserRole)
        );
        
        return Ok();

    }
    
    [HttpGet("ice-servers")]
    public IActionResult GetIceServers()
    {
        // Exemplo de retorno para configuração de WebRTC no Frontend
        var iceServers = new[]
        {
            new { urls = new[] { "stun:stun.l.google.com:19302" } },
            // Adicione seu servidor COTURN aqui para conexões 4G/Mobile:
            // new { urls = new[] { "turn:seu-turn.com:3478" }, username = "user", credential = "pass" }
        };

        return Ok(iceServers);
    }
}