using System.Globalization;
using Medora.Application.Caching;
using Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailabilityRange;

public class GetDoctorAvailabilityRangeUseCase(DoctorAvailabilityReader reader, DoctorAvailabilityCache cache)
{
    public async Task<List<DayAvailabilityOutput>> GetDoctorAvailabilityRange(GetDoctorAvailabilityRangeInput input)
    {
        EnsureRangeFitsWindow(input);

        var slotsByDay = await reader.Read(input.DoctorId, input.From, input.To);

        return [.. slotsByDay
            .OrderBy(pair => pair.Key)
            .Select(pair => new DayAvailabilityOutput(pair.Key, [.. pair.Value
                .Where(slot => DoctorAvailabilityReader.Matches(slot, input.Type))
                .Select(slot => new AvailableSlotOutput(
                    slot.SlotTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                    slot.Type,
                    new DateTimeOffset(slot.StartDateTime, TimeSpan.Zero),
                    new DateTimeOffset(slot.EndDateTime, TimeSpan.Zero),
                    slot.TimeZoneId))]))];
    }

    private void EnsureRangeFitsWindow(GetDoctorAvailabilityRangeInput input)
    {
        if (input.To < input.From)
            throw new ArgumentException("A data final não pode ser anterior à inicial.");

        var requestedDays = input.To.DayNumber - input.From.DayNumber + 1;

        if (requestedDays > cache.WindowDays)
            throw new ArgumentException($"O intervalo não pode passar de {cache.WindowDays} dias.");
    }
}
