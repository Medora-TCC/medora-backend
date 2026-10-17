using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;

namespace Medora.Application.UseCases.MedicalRecords.GetByAppointment;

public class GetMedicalRecordByAppointmentUseCase(AppointmentAccessHelper appointmentAccess,IMedicalRecordRepository records)
{
    public async Task<MedicalRecordOutput?> Execute(GetMedicalRecordByAppointmentInput input, CancellationToken cancellationToken = default)
    {
        var access = await appointmentAccess.Resolve(input.UserId, input.AppointmentId);

        if (!access.AsDoctor)
            throw new UnauthorizedAccessException("Só o médico da consulta pode ver o prontuário.");

        var record = await records.GetByAppointmentIdAsync(input.AppointmentId, cancellationToken);

        return record is null ? null : MedicalRecordOutput.From(record);
    }
}
