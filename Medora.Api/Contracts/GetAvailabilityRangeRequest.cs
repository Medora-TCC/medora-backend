using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record GetAvailabilityRangeRequest(DateOnly From, DateOnly To, AvailabilityType? Type);
