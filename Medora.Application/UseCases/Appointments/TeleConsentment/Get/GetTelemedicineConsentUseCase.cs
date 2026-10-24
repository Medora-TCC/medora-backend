using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Appointments.TeleConsentment.Get;

public class GetTelemedicineConsentUseCase(
    IPatientQueries patientQueries,
    IDoctorQueries doctorQueries,
    ITeleAppointmentQueries teleAppointmentQueries,
    IConsentTermQueries consentTermQueries)
{
    public async Task<TelemedicineConsentStatusOutput> Execute(Guid userId, long appointmentId)
    {
        var context = await teleAppointmentQueries.GetConsentContext(appointmentId)
            ?? throw new NotFoundException("Teleconsulta não encontrada.");

        var patientId = await patientQueries.GetPatientIdByUserId(userId);
        var isPatient = patientId == context.PatientId;

        var isDoctor = false;
        if (!isPatient)
        {
            var doctor = await doctorQueries.GetContextDoctorByUserId(userId);
            isDoctor = doctor?.DoctorId == context.DoctorId;
        }

        if (!isPatient && !isDoctor)
            throw new NotFoundException("Teleconsulta não encontrada.");

        if (context.PatientConsentId is not null)
            return new TelemedicineConsentStatusOutput(true, false, context.AcceptedAt, null);

        var statusAllowsConsent = TelemedicineConsentRules.AllowedStatuses.Contains(context.Status);

        var term = isPatient && statusAllowsConsent
            ? await consentTermQueries.GetCurrentTerm(ConsentTermType.Telemedicine)
            : null;

        return new TelemedicineConsentStatusOutput(
            Accepted: false,
            CanAccept: term is not null,
            AcceptedAt: null,
            Term: term);
    }
}