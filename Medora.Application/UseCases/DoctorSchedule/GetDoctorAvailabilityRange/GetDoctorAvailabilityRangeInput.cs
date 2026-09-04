using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailabilityRange;

public record GetDoctorAvailabilityRangeInput(Guid DoctorId, DateOnly From, DateOnly To, AvailabilityType? Type);
