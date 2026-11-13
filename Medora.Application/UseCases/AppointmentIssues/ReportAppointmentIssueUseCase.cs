using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.AppointmentIssues;

/// <summary>
/// Lets the patient report a problem with a paid teleconsultation, choosing a predefined reason.
/// The report holds the doctor's payout until an administrator resolves it.
/// </summary>
public class ReportAppointmentIssueUseCase(
    IPatientQueries patientQueries,
    IAppointmentRepository appointmentRepository,
    IAppointmentIssueRepository issueRepository,
    IPayoutRepository payoutRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>
    /// How long after the start the patient can still report a problem.
    /// </summary>
    public static readonly TimeSpan ReportWindow = TimeSpan.FromDays(7);

    /// <summary>
    /// Opens a report for the appointment and holds its payout.
    /// </summary>
    /// <param name="userId">The logged patient's user identifier.</param>
    /// <param name="appointmentId">The appointment identifier.</param>
    /// <param name="reason">The predefined problem.</param>
    public async Task<AppointmentIssueDto> Report(Guid userId, long appointmentId, AppointmentIssueReason reason)
    {
        if (!Enum.IsDefined(reason))
            throw new ArgumentException("Motivo inválido.", nameof(reason));

        var patientId = await patientQueries.GetPatientIdByUserId(userId);
        var appointment = await appointmentRepository.GetByIdAsync(appointmentId);

        if (patientId is null || appointment is null || appointment.PatientId != patientId)
            throw new NotFoundException("Consulta não encontrada.");

        if (appointment.Type != AvailabilityType.Online)
            throw new ConflictException("Só é possível relatar problema de teleconsulta.");

        var now = timeProvider.GetUtcNow();

        // Concluída antes do horário marcado também pode ser relatada
        if (appointment.StartDateTime > now && appointment.Status != AppointmentStatus.Completed)
            throw new ConflictException("O problema só pode ser relatado depois do horário da consulta ou da conclusão.");

        if (now - appointment.StartDateTime > ReportWindow)
            throw new ConflictException($"O prazo para relatar problema é de {ReportWindow.TotalDays:0} dias após a consulta.");

        if (await issueRepository.GetByAppointmentIdAsync(appointmentId) is not null)
            throw new ConflictException("Já existe um relato para esta consulta.");

        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(appointmentId);

        if (payment is null || payment.Status != PaymentStatus.Captured)
            throw new ConflictException("Esta consulta não tem um pagamento a ser analisado.");

        if (await payoutRepository.IsCreditedAsync(payment.Id))
            throw new ConflictException("O repasse desta consulta já foi fechado. Fale com o suporte.");

        var issue = AppointmentIssue.Open(appointmentId, patientId.Value, reason);
        await issueRepository.AddAsync(issue);

        if (!payment.IsHeld)
            payment.Hold($"Relato do paciente: {AppointmentIssueLabels.Of(reason)}", userId);

        await unitOfWork.CommitAsync();

        return ToDto(issue);
    }

    /// <summary>
    /// Gets the logged patient's report for an appointment.
    /// </summary>
    /// <param name="userId">The logged patient's user identifier.</param>
    /// <param name="appointmentId">The appointment identifier.</param>
    public async Task<AppointmentIssueDto> GetMine(Guid userId, long appointmentId)
    {
        var patientId = await patientQueries.GetPatientIdByUserId(userId);
        var issue = await issueRepository.GetByAppointmentIdAsync(appointmentId);

        if (patientId is null || issue is null || issue.PatientId != patientId)
            throw new NotFoundException("Nenhum relato para esta consulta.");

        return ToDto(issue);
    }

    internal static AppointmentIssueDto ToDto(AppointmentIssue issue) => new(
        issue.Id,
        issue.AppointmentId,
        issue.Reason,
        AppointmentIssueLabels.Of(issue.Reason),
        issue.Status,
        issue.Resolution,
        issue.CreatedAt,
        issue.ResolvedAt);
}
