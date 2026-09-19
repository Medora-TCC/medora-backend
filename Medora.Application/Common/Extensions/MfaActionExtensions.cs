using Medora.Domain.Enums;

namespace Medora.Application.Common.Extensions;

public static class MfaActionExtensions
{
    public static string ToValue(this MfaAction action) => action switch
    {
        MfaAction.ChangePassword => "change_password",
        MfaAction.CreateBackupCodes => "create_backup_code",
        MfaAction.EmailVerification => "email_verification",
        MfaAction.Login => "login",
        MfaAction.ResetPassword => "reset_password",
        _ => throw new ArgumentOutOfRangeException(nameof(action))
    };
}