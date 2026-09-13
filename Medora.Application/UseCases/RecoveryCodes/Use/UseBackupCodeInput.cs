namespace Medora.Application.UseCases.RecoveryCodes.Use;

public record UseBackupCodeInput(string BackupCode, string? UserId);