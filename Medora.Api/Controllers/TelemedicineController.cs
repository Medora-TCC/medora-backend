using System.Security.Claims;
using Medora.Api.Hubs;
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

public class TelemedicineController(TeleAppointmentHub teleAppointmentHub) : ControllerBase
{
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