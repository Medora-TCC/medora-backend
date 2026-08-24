using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailabilityRange;

public record DayAvailabilityOutput(DateOnly Date, List<AvailableSlotOutput> Slots);
