using Medora.Domain.Enums;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

public record GetDoctorAvailableSlotsInput(Guid DoctorId, DateOnly Date, AvailabilityType? Type);
