using System.Globalization;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.DoctorSchedule.Queries;

namespace Medora.Application.UseCases.DoctorSchedule.GetDoctorDailySchedule;

public class GetDoctorDailyScheduleUseCase(
    IDoctorScheduleQueries doctorScheduleQueries,
    CurrentDoctorHelper currentDoctor)
{
    public async Task<List<DailyScheduleSlotOutput>> GetDoctorDailySchedule(GetDoctorDailyScheduleInput input)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(input.UserId);

        var slots = await doctorScheduleQueries.GetDoctorDailySchedule(doctorId, input.Date);

        return [.. slots.Select(ToOutput)];
    }

    private static DailyScheduleSlotOutput ToOutput(AppointmentScheduleQuery slot) =>
        new(
            slot.ScheduleId,
            slot.SlotTime.ToString("HH:mm", CultureInfo.InvariantCulture),
            slot.StartDateTime,
            slot.EndDateTime,
            slot.Status,
            slot.Type,
            slot.PatientId,
            slot.PatientName,
            slot.AppointmentId);
}
