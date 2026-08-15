using System.Globalization;
using Medora.Application.Interfaces.Data.Dapper.Queries;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorAvailableSlots;

public class GetDoctorAvailableSlotsUseCase(IDoctorScheduleQueries doctorScheduleQueries)
{
    public async Task<List<AvailableSlotOutput>> GetDoctorAvailableSlots(GetDoctorAvailableSlotsInput input)
    {
        var slots = await doctorScheduleQueries.GetDoctorAvailableSlots(input.DoctorId, input.Date, input.Type);

        return [.. slots.Select(slot =>
            new AvailableSlotOutput(slot.SlotTime.ToString("HH:mm", CultureInfo.InvariantCulture), slot.Type))];
    }
}
