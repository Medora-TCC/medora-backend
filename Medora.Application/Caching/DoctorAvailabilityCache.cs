using System.Globalization;
using System.Text.Json;
using Medora.Application.Interfaces.Data;
using Medora.Application.UseCases.DoctorSchedule.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.Caching;

public sealed class DoctorAvailabilityCache(IRedisService redis, TimeProvider timeProvider, DoctorAvailabilityCacheOptions options)
{
    private const string KeyPrefix = "avail";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private sealed record CachedSlot(string Time, string Type, string? Start, string? End, string? TimeZoneId);

    public int WindowDays => options.WindowDays;

    public static string Key(Guid doctorId, DateOnly date) => $"{KeyPrefix}:{doctorId}:{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    public DateOnly Today()
    {
        var timeZone = TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZoneId, out var found)
            ? found
            : TimeZoneInfo.Utc;

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), timeZone).DateTime);
    }

    public bool IsInWindow(DateOnly date)
    {
        var today = Today();

        return date >= today && date < today.AddDays(options.WindowDays);
    }

    public async Task<Dictionary<DateOnly, List<AvailableSlotQuery>>> GetDays(Guid doctorId, IReadOnlyList<DateOnly> days)
    {
        var hits = new Dictionary<DateOnly, List<AvailableSlotQuery>>();

        if (days.Count == 0)
            return hits;

        var values = await redis.GetManyAsync([.. days.Select(day => Key(doctorId, day))]);

        for (var index = 0; index < days.Count; index++)
        {
            var slots = Deserialize(days[index], values[index]);

            if (slots is not null)
                hits[days[index]] = slots;
        }

        return hits;
    }

    public Task SetDays(Guid doctorId, IReadOnlyDictionary<DateOnly, List<AvailableSlotQuery>> slotsByDay)
    {
        if (slotsByDay.Count == 0)
            return Task.CompletedTask;

        var payload = slotsByDay.ToDictionary(
            pair => Key(doctorId, pair.Key),
            pair => JsonSerializer.Serialize(
                pair.Value.Select(slot => new CachedSlot(
                    slot.SlotTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                    slot.Type.ToString(),
                    slot.StartDateTime.ToString("O", CultureInfo.InvariantCulture),
                    slot.EndDateTime.ToString("O", CultureInfo.InvariantCulture),
                    slot.TimeZoneId)),
                JsonOptions));

        return redis.SetManyAsync(payload, options.Ttl);
    }

    public Task InvalidateDay(Guid doctorId, DateOnly date) => redis.KeyDeleteAsync(Key(doctorId, date));

    public Task<long> InvalidateWindow(Guid doctorId)
    {
        var start = Today().AddDays(-1);

        var keys = Enumerable
            .Range(0, options.WindowDays + 2)
            .Select(offset => Key(doctorId, start.AddDays(offset)))
            .ToList();

        return redis.KeyDeleteAsync(keys);
    }

    private static bool TryParseUtc(string? raw, out DateTime value)
    {
        value = default;

        return raw is not null
               && DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
    }

    private static List<AvailableSlotQuery>? Deserialize(DateOnly day, string? raw)
    {
        if (raw is null)
            return null;

        List<CachedSlot>? cached;

        try
        {
            cached = JsonSerializer.Deserialize<List<CachedSlot>>(raw, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }

        if (cached is null)
            return null;

        var slots = new List<AvailableSlotQuery>(cached.Count);

        foreach (var slot in cached)
        {
            if (!TimeOnly.TryParseExact(slot.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
                || !Enum.TryParse<AvailabilityType>(slot.Type, out var type)
                || slot.TimeZoneId is null
                || !TryParseUtc(slot.Start, out var start)
                || !TryParseUtc(slot.End, out var end))
                return null;

            slots.Add(new AvailableSlotQuery(day, time, type, start, end, slot.TimeZoneId));
        }

        return slots;
    }
}
