using FluentValidation;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.MedicalRecords.SaveDraft;

/// <summary>
/// Salvamento automático: o front chama a cada pausa na digitação. A primeira chamada
/// cria o rascunho da consulta; as seguintes só trocam o texto, até a finalização.
/// </summary>
public class SaveMedicalRecordDraftUseCase(
    IValidator<SaveMedicalRecordDraftInput> validator,
    AppointmentAccessHelper appointmentAccess,
    IMedicalRecordRepository records,
    IUnitOfWork unitOfWork)
{
    private const string AppointmentUniqueIndexName = "IX_MedicalRecords_AppointmentId";

    public static readonly AppointmentStatus[] Writable =
        [AppointmentStatus.Confirmed, AppointmentStatus.InProgress, AppointmentStatus.Completed];

    public async Task<MedicalRecordOutput> Execute(SaveMedicalRecordDraftInput input, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(input, cancellationToken);

        var access = await appointmentAccess.Resolve(input.UserId, input.AppointmentId);

        if (!access.AsDoctor)
            throw new UnauthorizedAccessException("Só o médico da consulta pode escrever o prontuário.");

        var appointment = access.Appointment;

        if (!Writable.Contains(appointment.Status))
            throw new ConflictException("O prontuário só pode ser escrito em consultas confirmadas, em andamento ou concluídas.");

        var record = await records.GetByAppointmentIdAsync(appointment.Id, cancellationToken);

        if (record is null)
        {
            record = new MedicalRecord
            {
                AppointmentId = appointment.Id,
                DoctorId = appointment.DoctorId,
                PatientId = appointment.PatientId
            };

            await records.AddAsync(record, cancellationToken);
        }

        if (record.IsFinalized)
            throw new ConflictException("O prontuário já foi finalizado e não pode mais ser alterado.");

        record.SetAlltextFromMedicalRecord(input.ContentJson);

        try
        {
            await unitOfWork.CommitAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException ex) when (ex.ConstraintName == AppointmentUniqueIndexName)
        {
            throw new ConflictException("O prontuário desta consulta foi aberto em outra aba. Recarregue a página.");
        }

        return MedicalRecordOutput.From(record);
    }
}
