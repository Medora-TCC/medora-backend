using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard;

public class GetDoctorDashboardUseCase(
    TimeProvider timeProvider,
    IDoctorQueries doctorQueries,
    IAppointmentQueries appointmentQueries,
    IRateQueries rateQueries)
{
    private const int UpcomingAppointmentsLimit = 3;
    private const int PendingMedicalRecordsLimit = 3;

    public async Task<DoctorDashboardResponse> Execute(Guid userId)
    {
        var doctor = await doctorQueries.GetContextDoctorByUserId(userId)
            ?? throw new NotFoundException("Médico não encontrado.");

        var timeZoneId = doctor.TimeZoneId is { } tz && ScheduleTime.IsKnownTimeZone(tz)
            ? tz
            : Medora.Domain.Models.DoctorSchedule.DefaultTimeZoneId;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        var nowUtc = timeProvider.GetUtcNow();
        var today = ScheduleTime.LocalDate(nowUtc, timeZone);

        var startOfTodayUtc = ScheduleTime.ToUtc(today, TimeOnly.MinValue, timeZone);
        var endOfTodayUtc = ScheduleTime.ToUtc(today.AddDays(1), TimeOnly.MinValue, timeZone);

        var firstOfMonth = new DateOnly(today.Year, today.Month, 1);
        var startOfMonthUtc = ScheduleTime.ToUtc(firstOfMonth, TimeOnly.MinValue, timeZone);
        var endOfMonthUtc = ScheduleTime.ToUtc(firstOfMonth.AddMonths(1), TimeOnly.MinValue, timeZone);

        var upcomingTask = appointmentQueries.GetDoctorAppointments(
            doctor.DoctorId, page: 1, pageSize: UpcomingAppointmentsLimit,
            from: nowUtc, to: endOfTodayUtc);

        var rateTask = rateQueries.GetRatesAverageAndTotalAsync(userId);

        // TODO: todayCountTask           (startOfTodayUtc, endOfTodayUtc)
        // TODO: pendingConfirmationTask  (nowUtc em diante)
        // TODO: monthRevenueTask         (startOfMonthUtc, endOfMonthUtc)
        // TODO: activeTeleTask
        // TODO: pendingRecordsTask       (PendingMedicalRecordsLimit)

        await Task.WhenAll(upcomingTask, rateTask /*, ...as outras */);

        var upcoming = upcomingTask.Result
            .Select(a => new UpcomingAppointmentItem
            {
                Id = a.AppointmentId,
                Type = a.Type,
                StartDateTime = a.StartDateTime,
                PatientName = a.PatientName,
                Status = a.Status
            })
            .ToList();

        return new DoctorDashboardResponse(
            DoctorName: doctor.DoctorName,
            TodayCount: 0,                 // TODO
            PendingConfirmationCount: 0,   // TODO
            MonthRevenue: 0,               // TODO
            Rate: rateTask.Result,
            UpcomingAppointments: upcoming,
            ActiveTeleconsultation: null,  // TODO
            PendingMedicalRecords: new PendingMedicalRecordsBlock(0, [])); // TODO
    }
}
