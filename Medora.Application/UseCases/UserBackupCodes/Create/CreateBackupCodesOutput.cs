namespace Medora.Application.UseCases.UserBackupCodes.Create;

public record CreateBackupCodesOutput(
    List<string> RecoveryCodes
);