using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class PaymentQueries(ISqlConnectionFactory connectionFactory) : IPaymentQueries
{
    public async Task<decimal> GetMonthRevenue(Guid doctorId, DateTimeOffset from, DateTimeOffset to)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
            SELECT COALESCE(SUM(pay.""{nameof(Payment.Amount)}""), 0)
            FROM ""Payments"" pay
            INNER JOIN ""Appointments"" a ON a.""{nameof(Appointment.Id)}"" = pay.""{nameof(Payment.AppointmentId)}""
            WHERE a.""{nameof(Appointment.DoctorId)}"" = @DoctorId
            AND a.""{nameof(Appointment.StartDateTime)}"" >= @From
            AND a.""{nameof(Appointment.StartDateTime)}"" <  @To
            AND a.""{nameof(Appointment.Status)}"" = @AppointmentStatus 
            AND pay.""{nameof(Payment.Status)}""   = @PaymentStatus         
            AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL
            AND pay.""{nameof(Payment.DeletedAt)}"" IS NULL";

        return await connection.ExecuteScalarAsync<decimal>(sql, new
        {
            DoctorId = doctorId,
            From = from,
            To = to,
            AppointmentStatus = AppointmentStatus.Completed.ToString(),
            PaymentStatus = PaymentStatus.Captured.ToString()            
        });
    }
}
