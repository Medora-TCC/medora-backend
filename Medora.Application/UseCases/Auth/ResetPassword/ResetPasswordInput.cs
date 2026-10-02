namespace Medora.Application.UseCases.Auth.ResetPassword;

public record ResetPasswordInput(string Email, string Code, string Password);