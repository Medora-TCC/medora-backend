namespace Medora.Application.UseCases.Auth.Login;

public record LoginInput(string Email, string Password, string? DeviceId);