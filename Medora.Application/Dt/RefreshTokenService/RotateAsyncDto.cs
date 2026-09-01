namespace Medora.Application.Dt.RefreshTokenService;

public record RotateAsyncDto(
    bool Valid, 
    string? NewToken, 
    string? UserId
    );