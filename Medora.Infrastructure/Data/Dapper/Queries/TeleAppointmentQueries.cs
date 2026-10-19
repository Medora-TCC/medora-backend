using Dapper;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.UseCases.Appointments.TeleConsentment;
using Medora.Domain.Models;
using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Dapper.Queries;

public class TeleAppointmentQueries(ISqlConnectionFactory connectionFactory) : ITeleAppointmentQueries
{
    public async Task<TeleConsentContext?> GetConsentContext(long appointmentId)
    {
        using var connection = connectionFactory.CreateConnection();

        const string sql = @$"
        SELECT a.""{nameof(Appointment.PatientId)}""         AS ""{nameof(TeleConsentContext.PatientId)}"",
               a.""{nameof(Appointment.DoctorId)}""          AS ""{nameof(TeleConsentContext.DoctorId)}"",
               a.""{nameof(Appointment.Status)}""            AS ""{nameof(TeleConsentContext.Status)}"",
               t.""{nameof(TeleAppointment.PatientConsentId)}"" AS ""{nameof(TeleConsentContext.PatientConsentId)}"",
               uc.""{nameof(UserConsent.AcceptedAt)}""       AS ""{nameof(TeleConsentContext.AcceptedAt)}""
        FROM ""TeleAppointments"" t
        INNER JOIN ""Appointments"" a ON a.""{nameof(Appointment.Id)}"" = t.""{nameof(TeleAppointment.AppointmentId)}""
        LEFT JOIN ""UserConsents"" uc ON uc.""{nameof(UserConsent.Id)}"" = t.""{nameof(TeleAppointment.PatientConsentId)}""
        WHERE t.""{nameof(TeleAppointment.AppointmentId)}"" = @AppointmentId
          AND t.""{nameof(TeleAppointment.DeletedAt)}"" IS NULL
          AND a.""{nameof(Appointment.DeletedAt)}"" IS NULL";

        return await connection.QueryFirstOrDefaultAsync<TeleConsentContext>(sql, new { AppointmentId = appointmentId });
    }
}
