namespace Medora.Application.UseCases.UserBackupCodes.Create;

public record CreateMfaBackupsCodesInput(
    string? UserId,
    string Token
);