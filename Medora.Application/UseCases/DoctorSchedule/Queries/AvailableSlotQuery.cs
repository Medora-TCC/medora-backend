using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.Queries;

public record AvailableSlotQuery(TimeOnly SlotTime, AvailabilityType Type);
