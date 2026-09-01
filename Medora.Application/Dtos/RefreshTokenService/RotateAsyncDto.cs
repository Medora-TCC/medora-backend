namespace Medora.Application.Dtos.RefreshTokenService;

public record RotateAsyncDto(
    bool Valid, 
    string? NewToken, 
    string? UserId
    );