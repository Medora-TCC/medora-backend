using Medora.Api.Extensions;
using Medora.Api.Filters;
using Medora.Application.UseCases.Auth.ForgotPassword;
using Medora.Application.UseCases.Auth.Login;
using Medora.Application.UseCases.Auth.Logout;
using Medora.Application.UseCases.Auth.RefreshToken;
using Medora.Application.UseCases.Auth.ResetPassword;
using Medora.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using LoginRequest = Medora.Api.Contracts.Auth.LoginRequest;
using RefreshRequest = Medora.Api.Contracts.Auth.RefreshRequest;

namespace Medora.Api.Controllers;

[ApiController]
[EnableRateLimiting("Login")]
[Route("api/auth")]
public class AuthController(
    IConfiguration config,
    LoginUseCase loginUseCase,
    RefreshUseCase refreshUseCase,
    ForgotPasswordUseCase forgotPasswordUseCase,
    ResetPasswordUseCase  resetPasswordUseCase,
    LogoutUseCase logoutUseCase) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [Audit(AuditProcesses.Login)]
    public async Task<ActionResult<LoginOutput>> Login([FromBody] LoginRequest loginRequest)
    {
        Request.Cookies.TryGetValue("trusted-device-id", out var deviceId);

        var output = await loginUseCase.Login(new LoginInput(loginRequest.Email, loginRequest.Password, deviceId ?? loginRequest.DeviceId));

        var expirationHours = config.GetValue<int>("Jwt:RefreshTokenExpirationHours");
        
        Response.WriteRefreshTokenCookie(output.RefreshToken, expirationHours);

        return Ok(output);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting("Refresh")]
    public async Task<ActionResult<RefreshOutput>> Refresh([FromBody] RefreshRequest request)
    {
        Request.Cookies.TryGetValue("refresh-token", out var token);

        var output = await refreshUseCase.Refresh(new RefreshInput(token ?? request.RefreshToken));
        
        var expirationHours = config.GetValue<int>("Jwt:RefreshTokenExpirationHours");
        
        Response.DeleteRefreshTokenCookie();
        Response.WriteRefreshTokenCookie(output.RefreshToken, expirationHours);

        return Ok(output);
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [Audit(AuditProcesses.ForgotPassword)]
    [EnableRateLimiting("ForgotPassword")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        await forgotPasswordUseCase.Init(new ForgotPasswordInput(request.Email));

        return Ok();
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    [Audit(AuditProcesses.ResetPassword)]
    [EnableRateLimiting("ForgotPassword")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        await resetPasswordUseCase.Reset(new ResetPasswordInput(request.Email, request.ResetCode, request.NewPassword));
        
        return Ok();
    }

    [Authorize]
    [HttpPost("logout")]
    [Audit(AuditProcesses.Logout)]
    public async Task<IActionResult> Logout()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        await logoutUseCase.Logout(new LogoutInput(userId));

        Response.DeleteRefreshTokenCookie();

        return NoContent();
    }
}