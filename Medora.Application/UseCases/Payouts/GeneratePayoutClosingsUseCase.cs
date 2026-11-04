using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Builds the monthly closings: for each doctor, the completed teleconsultations not paid yet (credits)
/// minus the refunds of teleconsultations already credited (debits).
/// </summary>
public class GeneratePayoutClosingsUseCase(
    IPayoutRepository payoutRepository,
    IPayoutQueries payoutQueries,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Shows what each doctor would receive if the closings of the month were generated now.
    /// </summary>
    /// <param name="referenceMonth">Any day of the reference month.</param>
    public async Task<List<PayoutPreviewItem>> Preview(DateOnly referenceMonth)
    {
        var plans = await BuildPlans(referenceMonth);
        var closedDoctors = await payoutRepository.GetDoctorsClosedInMonthAsync(referenceMonth);
        var names = await payoutQueries.GetDoctorNames(plans.Keys);

        return plans
            .Select(plan => new PayoutPreviewItem(
                plan.Key,
                names.GetValueOrDefault(plan.Key, string.Empty),
                plan.Value.Credits.Count,
                plan.Value.Credits.Sum(item => item.Amount),
                plan.Value.Debits.Count,
                plan.Value.Debits.Sum(item => item.Amount),
                plan.Value.Total,
                closedDoctors.Contains(plan.Key),
                [.. plan.Value.Consultations.OrderBy(consultation => consultation.AppointmentStartDateTime)]))
            .OrderBy(item => item.DoctorName)
            .ToList();
    }

    /// <summary>
    /// Creates the closings of a finished month, awaiting approval. Doctors already closed in the month
    /// or whose total is not positive are skipped; their items wait for the next closing.
    /// </summary>
    /// <param name="referenceMonth">Any day of the reference month.</param>
    /// <returns>The identifiers of the created closings.</returns>
    public async Task<List<long>> Generate(DateOnly referenceMonth)
    {
        if (PayoutRules.MonthEnd(referenceMonth) > timeProvider.GetUtcNow())
            throw new ConflictException("O fechamento só pode ser gerado depois que o mês terminar.");

        var plans = await BuildPlans(referenceMonth);
        var closedDoctors = await payoutRepository.GetDoctorsClosedInMonthAsync(referenceMonth);

        var closings = plans
            .Where(plan => !closedDoctors.Contains(plan.Key) && plan.Value.Total > 0)
            .Select(plan => PayoutClosing.Create(plan.Key, referenceMonth, [.. plan.Value.Credits, .. plan.Value.Debits]))
            .ToList();

        if (closings.Count == 0)
            throw new ConflictException("Não há valores a repassar neste mês.");

        foreach (var closing in closings)
            await payoutRepository.AddClosingAsync(closing);

        await unitOfWork.CommitAsync();

        return closings.Select(closing => closing.Id).ToList();
    }

    private async Task<Dictionary<Guid, DoctorPlan>> BuildPlans(DateOnly referenceMonth)
    {
        var credits = await payoutRepository.GetCreditCandidatesAsync(PayoutRules.MonthEnd(referenceMonth));
        var debits = await payoutRepository.GetDebitCandidatesAsync();

        var plans = new Dictionary<Guid, DoctorPlan>();

        foreach (var payment in credits)
        {
            var plan = PlanOf(plans, payment.Appointment.DoctorId);

            plan.Credits.Add(PayoutClosingItem.Credit(payment.Id, payment.Amount));
            plan.Consultations.Add(new PayoutPreviewConsultation(payment.AppointmentId, payment.Appointment.StartDateTime, payment.Amount));
        }

        foreach (var payment in debits)
            PlanOf(plans, payment.Appointment.DoctorId).Debits.Add(PayoutClosingItem.Debit(payment.Id, payment.Amount));

        return plans;
    }

    private static DoctorPlan PlanOf(Dictionary<Guid, DoctorPlan> plans, Guid doctorId)
    {
        if (!plans.TryGetValue(doctorId, out var plan))
        {
            plan = new DoctorPlan();
            plans[doctorId] = plan;
        }

        return plan;
    }

    private sealed class DoctorPlan
    {
        public List<PayoutClosingItem> Credits { get; } = [];

        public List<PayoutClosingItem> Debits { get; } = [];

        public List<PayoutPreviewConsultation> Consultations { get; } = [];

        public decimal Total => Credits.Sum(item => item.Amount) - Debits.Sum(item => item.Amount);
    }
}
