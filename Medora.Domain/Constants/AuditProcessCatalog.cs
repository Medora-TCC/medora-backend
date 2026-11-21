using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Text;

namespace Medora.Domain.Constants;

public record AuditProcessInfo(string Code, string Label);

public static class AuditProcessCatalog
{
    public static readonly IReadOnlyList<AuditProcessInfo> All = typeof(AuditProcesses)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral)
        .Select(field =>
        {
            var code = (string)field.GetRawConstantValue()!;
            var label = field.GetCustomAttribute<DescriptionAttribute>()?.Description ?? code;
            return new AuditProcessInfo(code, label);
        })
        .OrderBy(process => process.Label)
        .ToList();
}
