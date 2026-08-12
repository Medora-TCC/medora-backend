namespace Medora.Application.UseCases.Auth.RefreshToken;

public record RefreshInput
{
    public string? RefreshToken { get;  init; }
};