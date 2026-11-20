using Medora.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Audit;

public static class AuditRetentionPolicy
{
    private static readonly TimeSpan Minimum = TimeSpan.FromDays(365 * 5);

    private static readonly TimeSpan MedicalAndLegal = TimeSpan.FromDays(365 * 20);

    private static readonly Dictionary<string, TimeSpan> ByProcess = new()
    {
        [AuditProcesses.ViewMedicalRecord] = MedicalAndLegal,
        [AuditProcesses.UpdateMedicalRecord] = MedicalAndLegal,
        [AuditProcesses.IssuePrescription] = MedicalAndLegal,
        [AuditProcesses.ViewPrescription] = MedicalAndLegal,
        [AuditProcesses.SignDocument] = MedicalAndLegal,
        [AuditProcesses.AcceptTelemedicineConsent] = MedicalAndLegal,
        [AuditProcesses.DataChange] = MedicalAndLegal,
        [AuditProcesses.FinalizeMedicalRecord] = MedicalAndLegal,
    };

    /// <summary>
    /// As regras da rotina de expurgo: uma por processo com prazo próprio,
    /// e a regra geral (processo nulo) para todo o resto.
    /// </summary>
    public static IEnumerable<(string? Process, TimeSpan Retention)> Rules() =>
        ByProcess.Select(rule => ((string?)rule.Key, rule.Value)).Append((null, Minimum));

    public static TimeSpan For(string? process) =>
        process is not null && ByProcess.TryGetValue(process, out var retention) ? retention : Minimum;
}