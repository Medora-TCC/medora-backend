using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Appointments.TeleConsentment;

public class AcceptTelemedicineConsentUseCase(
    IPatientQueries patientQueries,
    ITeleAppointmentRepository teleAppointmentRepository,
    IConsentTermQueries consentTermQueries,
    IUnitOfWork unitOfWork)
{
    private static readonly AppointmentStatus[] AllowedStatuses =
        [AppointmentStatus.Scheduled, AppointmentStatus.AwaitingConfirmation, AppointmentStatus.Confirmed];

    public async Task Execute(Guid userId, long appointmentId, string ipAddress, string userAgent)
    {
        var patientId = await patientQueries.GetPatientIdByUserId(userId)
            ?? throw new NotFoundException("Paciente não encontrado.");

        var tele = await teleAppointmentRepository.GetWithAppointment(appointmentId);
        if (tele is null || tele.Appointment.PatientId != patientId)
            throw new NotFoundException("Teleconsulta não encontrada.");

        if (!AllowedStatuses.Contains(tele.Appointment.Status))
            throw new ArgumentException("Não é possível aceitar o termo de uma consulta encerrada ou cancelada.");

        if (tele.HasPatientConsent)
            throw new InvalidOperationException("O termo desta teleconsulta já foi aceito.");

        var term = await consentTermQueries.GetCurrentTerm(ConsentTermType.Telemedicine)
            ?? throw new NotFoundException("Nenhum termo de telemedicina vigente.");

        var consent = new UserConsent();
        consent.AcceptTerm(userId, term.Id, ipAddress, userAgent);
        tele.RegisterPatientConsent(consent);

        await unitOfWork.CommitAsync();
    }
}
