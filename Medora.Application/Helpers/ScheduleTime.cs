using System.Globalization;

namespace Medora.Application.Helpers;

public static class ScheduleTime
{
    public static bool IsKnownTimeZone(string timeZoneId) =>
        !string.IsNullOrWhiteSpace(timeZoneId)
        && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out _);

    public static DateOnly TodayIn(string timeZoneId)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime);
    }

    public static bool IsInThePast(DateOnly date, string timeZoneId) => date < TodayIn(timeZoneId);

    public static DateTimeOffset ToUtc(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(time);
        var offset = timeZone.GetUtcOffset(local);

        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    public static bool IsExactMultiple(TimeOnly startTime, TimeOnly endTime, int slotDurationMinutes)
    {
        if (slotDurationMinutes <= 0 || endTime <= startTime)
            return true;

        return (endTime - startTime).TotalMinutes % slotDurationMinutes == 0;
    }

    public static DateOnly LocalDate(DateTimeOffset utc, TimeZoneInfo timeZone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, timeZone).DateTime);

    public static string FormatLocal(DateTimeOffset utc, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTime(utc, timeZone).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
}
