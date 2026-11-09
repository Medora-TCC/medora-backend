using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Enums;
using Medora.Domain.Shared;

namespace Medora.Application.Caching;

public sealed class DoctorAvailabilityReader(
    IDoctorScheduleQueries queries,
    IDoctorQueries doctorQueries,
    DoctorAvailabilityCache cache)
{
    public static bool Matches(AvailableSlotQuery slot, AvailabilityType? type) => type is null || slot.Type == type || slot.Type == AvailabilityType.Any;

    public async Task<Dictionary<DateOnly, List<AvailableSlotQuery>>> Read(Guid doctorId, DateOnly from, DateOnly to)
    {
        if (to < from)
            throw new ArgumentException("A data final não pode ser anterior à inicial.");

        var days = Days(from, to);

        // Médico fora da busca (não aprovado ou nunca verificado) não oferece horários,
        // e por isso também não pode ser agendado.
        if (!await IsBookable(doctorId))
            return days.ToDictionary(day => day, _ => new List<AvailableSlotQuery>());

        var cacheable = days.Where(cache.IsInWindow).ToList();

        var result = await cache.GetDays(doctorId, cacheable);

        var missing = days.Where(day => !result.ContainsKey(day)).ToList();

        if (missing.Count == 0)
            return result;

        var fetched = missing.ToDictionary(day => day, _ => new List<AvailableSlotQuery>());

        foreach (var (first, last) in ContiguousRuns(missing))
        {
            foreach (var slot in await queries.GetDoctorAvailableSlots(doctorId, first, last))
                fetched[slot.Date].Add(slot);
        }

        await cache.SetDays(doctorId, fetched.Where(pair => cache.IsInWindow(pair.Key)).ToDictionary());

        foreach (var (day, daySlots) in fetched)
            result[day] = daySlots;

        return result;
    }

    private async Task<bool> IsBookable(Guid doctorId)
    {
        var state = await doctorQueries.GetVerificationState(doctorId);

        return state is not null && CredentialVerification.IsPubliclyVisible(state.Status, state.VerificationDate);
    }

    private static IEnumerable<(DateOnly First, DateOnly Last)> ContiguousRuns(IReadOnlyList<DateOnly> days)
    {
        var first = days[0];
        var last = days[0];

        foreach (var day in days.Skip(1))
        {
            if (day.DayNumber == last.DayNumber + 1)
            {
                last = day;

                continue;
            }

            yield return (first, last);

            first = day;
            last = day;
        }

        yield return (first, last);
    }

    private static List<DateOnly> Days(DateOnly from, DateOnly to) => [.. Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays)];
}
