using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard;

public class GetDoctorDashboardUseCase(
    TimeProvider timeProvider,
    IDoctorQueries doctorQueries,
    IAppointmentQueries appointmentQueries,
    IRateQueries rateQueries,
    IPaymentQueries paymentQueries,
    IMedicalRecordQueries medicalRecordQueries)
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
        
        var todayCountTask = appointmentQueries.CountDoctorAppointments(
            doctor.DoctorId, startOfTodayUtc, endOfTodayUtc,
            [AppointmentStatus.Scheduled, AppointmentStatus.Confirmed, AppointmentStatus.Completed]);

        var pendingConfirmationTask = appointmentQueries.CountDoctorAppointments(
            doctor.DoctorId, nowUtc, DateTimeOffset.MaxValue,
             [AppointmentStatus.Scheduled]);
        var monthRevenueTask = paymentQueries.GetMonthRevenue(
            doctor.DoctorId, startOfMonthUtc, endOfMonthUtc);

        var activeTeleTask = appointmentQueries.GetActiveTeleconsultation(
            doctor.DoctorId, nowUtc, endOfTodayUtc);

        var pendingRecordsTask = medicalRecordQueries.GetPendingByDoctor(
            doctor.DoctorId, PendingMedicalRecordsLimit);

        await Task.WhenAll(upcomingTask, rateTask, monthRevenueTask, pendingConfirmationTask, todayCountTask,
            activeTeleTask, pendingRecordsTask);

#pragma warning disable CS8601 // Possible null reference assignment.
        var upcoming = upcomingTask.Result
            .Select(a => new UpcomingAppointmentItem
            {
                Id = a.AppointmentId,
                Type = a.Type,
                StartDateTime = a.StartDateTime,
                PatientName = a.PatientName,
                Status = a.Status,
                MeetingCode = a.MeetingCode
            })
            .ToList();
#pragma warning restore CS8601 // Possible null reference assignment.

        return new DoctorDashboardResponse(
            DoctorName: doctor.DoctorName,
            TodayCount: todayCountTask.Result,        
            PendingConfirmationCount: pendingConfirmationTask.Result,
            MonthRevenue: monthRevenueTask.Result, 
            Rate: rateTask.Result,
            UpcomingAppointments: upcoming,
            ActiveTeleconsultation: activeTeleTask.Result,  
            PendingMedicalRecords: pendingRecordsTask.Result);
    }
}
