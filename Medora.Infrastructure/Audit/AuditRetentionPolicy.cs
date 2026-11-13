using Medora.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Audit;

public static class AuditRetentionPolicy
{
    private static readonly TimeSpan General = TimeSpan.FromDays(365);
    private static readonly TimeSpan Security = TimeSpan.FromDays(365 * 2);
    private static readonly TimeSpan Financial = TimeSpan.FromDays(365 * 5);
    private static readonly TimeSpan MedicalAndLegal = TimeSpan.FromDays(365 * 20);

    private static readonly Dictionary<string, TimeSpan> ByProcess = new()
    {
        [AuditProcesses.Login] = Security,
        [AuditProcesses.Logout] = Security,
        [AuditProcesses.ForgotPassword] = Security,
        [AuditProcesses.ResetPassword] = Security,
        [AuditProcesses.ConfigureMfa] = Security,
        [AuditProcesses.UseBackupCode] = Security,

        [AuditProcesses.AuthorizePayment] = Financial,
        [AuditProcesses.ConfirmTeleconsultation] = Financial,
        [AuditProcesses.RefundPayment] = Financial,
        [AuditProcesses.UpdatePixKey] = Financial,
        [AuditProcesses.ApprovePayoutClosing] = Financial,

        [AuditProcesses.ViewMedicalRecord] = MedicalAndLegal,
        [AuditProcesses.UpdateMedicalRecord] = MedicalAndLegal,
        [AuditProcesses.IssuePrescription] = MedicalAndLegal,
        [AuditProcesses.SignDocument] = MedicalAndLegal,
        [AuditProcesses.AcceptTelemedicineConsent] = MedicalAndLegal,
        [AuditProcesses.DataChange] = MedicalAndLegal,
    };

    public static IEnumerable<(string? Process, TimeSpan Retention)> Rules() =>
        ByProcess.Select(rule => ((string?)rule.Key, rule.Value)).Append((null, General));

    public static TimeSpan For(string? process) =>
        process is not null && ByProcess.TryGetValue(process, out var retention) ? retention : General;
}