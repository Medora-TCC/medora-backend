using System.Globalization;
using Medora.Application.Exceptions;
using Medora.Domain.Models;

namespace Medora.Application.Helpers;

public static class ScheduleConflicts
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    public static void EnsureNoOverlap(IEnumerable<DoctorSchedule> candidates, IReadOnlyList<DoctorSchedule> existing)
    {
        var conflicts = candidates
            .SelectMany(candidate => existing.Where(candidate.OverlapsWith))
            .Distinct()
            .Select(Describe)
            .ToList();

        if (conflicts.Count > 0)
            throw new ConflictException("Já existe horário cadastrado que se sobrepõe a este. Altere ou desative o horário existente antes.", conflicts);
    }

    private static string Describe(DoctorSchedule rule)
    {
        var hours = $"{rule.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture)}–{rule.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture)}";

        if (rule.SpecificDate is { } date)
            return $"{date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)} {hours}";

        return $"{PtBr.DateTimeFormat.GetDayName(rule.WeekDay!.Value)} {hours}";
    }
}
