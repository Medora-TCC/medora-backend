namespace Medora.Api.Contracts;

public record CreateBlockRequest(DateOnly Date, TimeOnly StartTime, TimeOnly EndTime, string TimeZoneId);
