using Medora.Application.UseCases.Rates.GetAverageRate;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Dashboard.Dtos.Resposes;

public record DoctorDashboardResponse(
    string DoctorName,
    long TodayCount,
    long PendingConfirmationCount,
    decimal MonthRevenue,
    RatesAverageAndTotalResponse Rate,
    IReadOnlyList<UpcomingAppointmentItem> UpcomingAppointments,
    ActiveTeleconsultationItem? ActiveTeleconsultation,
    PendingMedicalRecordsBlock PendingMedicalRecords);
