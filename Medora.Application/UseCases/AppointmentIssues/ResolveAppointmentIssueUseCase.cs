using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.AppointmentIssues;

/// <summary>
/// Administrator decision on a patient report: release the doctor's payout or refund the patient.
/// </summary>
public class ResolveAppointmentIssueUseCase(
    IAppointmentIssueRepository issueRepository,
    IAppointmentRepository appointmentRepository,
    IPaymentGateway gateway,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Rejects the report: the payout is released and goes to the next closing.
    /// </summary>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    /// <param name="issueId">The report identifier.</param>
    public async Task ReleasePayout(Guid adminUserId, long issueId)
    {
        var (issue, payment) = await GetOpen(issueId);

        payment.ReleaseHold();
        issue.Resolve(AppointmentIssueResolution.PayoutReleased, adminUserId);
        await unitOfWork.CommitAsync();
    }

    /// <summary>
    /// Accepts the report: the patient is refunded and the doctor receives nothing for the appointment.
    /// </summary>
    /// <param name="adminUserId">The administrator's user identifier.</param>
    /// <param name="issueId">The report identifier.</param>
    public async Task RefundPatient(Guid adminUserId, long issueId)
    {
        var (issue, payment) = await GetOpen(issueId);

        if (payment.Status != PaymentStatus.Captured || string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            throw new ConflictException("O pagamento desta consulta não pode ser estornado.");

        var result = await gateway.RefundAsync(payment.GatewayPaymentId, RefundReason.PatientIssue.ToString());

        if (!result.Success)
            throw new PaymentFailedException(PaymentFailedException.RefundFailed, result.ErrorMessage);

        payment.Refund(RefundReason.PatientIssue);
        payment.ReleaseHold();
        issue.Resolve(AppointmentIssueResolution.PatientRefunded, adminUserId);
        await unitOfWork.CommitAsync();
    }

    private async Task<(AppointmentIssue Issue, Payment Payment)> GetOpen(long issueId)
    {
        var issue = await issueRepository.GetByIdAsync(issueId) ?? throw new NotFoundException("Relato não encontrado.");

        if (issue.Status != AppointmentIssueStatus.Open)
            throw new ConflictException("Este relato já foi resolvido.");

        var payment = await appointmentRepository.GetPaymentByAppointmentIdAsync(issue.AppointmentId)
                      ?? throw new NotFoundException("Pagamento não encontrado.");

        return (issue, payment);
    }
}
