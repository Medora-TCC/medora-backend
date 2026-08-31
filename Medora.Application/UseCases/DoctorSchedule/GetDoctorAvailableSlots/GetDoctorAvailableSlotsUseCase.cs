using System.Globalization;
using Medora.Application.Caching;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

public class GetDoctorAvailableSlotsUseCase(DoctorAvailabilityReader reader)
{
    public async Task<List<AvailableSlotOutput>> GetDoctorAvailableSlots(GetDoctorAvailableSlotsInput input)
    {
        var slotsByDay = await reader.Read(input.DoctorId, input.Date, input.Date);

        if (!slotsByDay.TryGetValue(input.Date, out var slots))
            return [];

        return [.. slots
            .Where(slot => DoctorAvailabilityReader.Matches(slot, input.Type))
            .Select(slot => new AvailableSlotOutput(
                    slot.SlotTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                    slot.Type,
                    new DateTimeOffset(slot.StartDateTime, TimeSpan.Zero),
                    new DateTimeOffset(slot.EndDateTime, TimeSpan.Zero),
                    slot.TimeZoneId))];
    }
}
