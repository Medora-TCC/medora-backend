using Medora.Domain.Models;

namespace Medora.Application.Caching;

public sealed record DoctorAvailabilityCacheOptions
{
    public TimeSpan Ttl { get; init; } = TimeSpan.FromHours(1);
    public int WindowDays { get; init; } = 30;
    public string TimeZoneId { get; init; } = DoctorSchedule.DefaultTimeZoneId;
}
