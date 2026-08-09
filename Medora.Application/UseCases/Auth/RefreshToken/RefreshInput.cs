namespace Medora.Application.UseCases.Auth.RefreshToken;

public record RefreshInput
{
    public required string UserId { init; get; }
    public string? RefreshToken { get;  init; }
};