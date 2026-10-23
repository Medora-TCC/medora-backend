using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.MedicalRecords.SaveDraft;

namespace Medora.Application.UseCases.MedicalRecords.GetByAppointment;

public class GetMedicalRecordByAppointmentUseCase(
    AppointmentAccessHelper appointmentAccess,
    IMedicalRecordRepository records)
{
    public async Task<AppointmentMedicalRecordOutput> Execute(GetMedicalRecordByAppointmentInput input, CancellationToken cancellationToken = default)
    {
        var access = await appointmentAccess.Resolve(input.UserId, input.AppointmentId);

        if (!access.AsDoctor)
            throw new UnauthorizedAccessException("Só o médico da consulta pode ver o prontuário.");

        var record = await records.GetByAppointmentIdAsync(input.AppointmentId, cancellationToken);
        var status = access.Appointment.Status;

        return new AppointmentMedicalRecordOutput(
            record is null ? null : MedicalRecordOutput.From(record),
            status,
            SaveMedicalRecordDraftUseCase.Writable.Contains(status));
    }
}
