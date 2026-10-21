using System.Globalization;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Application.UseCases.Payouts.Queries;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Pure payout rules: reference month boundaries and the status of a statement line.
/// </summary>
public static class PayoutRules
{
    // O fechamento segue o calendário da plataforma, que opera no horário de Brasília.
    private static readonly TimeZoneInfo PlatformTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    /// <summary>
    /// Parses a reference month in the "yyyy-MM" format into its first day.
    /// </summary>
    /// <param name="month">The month, such as "2026-10".</param>
    public static DateOnly ParseMonth(string? month)
    {
        if (!DateOnly.TryParseExact($"{month}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var firstDay))
            throw new ArgumentException("O mês deve estar no formato AAAA-MM.", nameof(month));

        return firstDay;
    }

    /// <summary>
    /// Gets the instant the reference month ends, in the platform time zone, expressed in UTC.
    /// </summary>
    /// <param name="referenceMonth">Any day of the reference month.</param>
    public static DateTimeOffset MonthEnd(DateOnly referenceMonth)
    {
        var nextMonth = new DateTime(referenceMonth.Year, referenceMonth.Month, 1).AddMonths(1);

        // O Npgsql só grava DateTimeOffset com offset zero em timestamptz.
        return new DateTimeOffset(nextMonth, PlatformTimeZone.GetUtcOffset(nextMonth)).ToUniversalTime();
    }

    /// <summary>
    /// Derives the payout status of a captured teleconsultation.
    /// </summary>
    public static PayoutStatementLine ToLine(PayoutStatementRow row)
    {
        var refunded = row.PaymentStatus == PaymentStatus.Refunded;
        var credited = row.ClosingId is not null;

        var status = (credited, refunded) switch
        {
            (true, _) when row.ClosingStatus == PayoutClosingStatus.Paid => PayoutLineStatus.Paid,
            (true, _) => PayoutLineStatus.InClosing,
            (false, true) => PayoutLineStatus.Canceled,
            _ when row.HeldAt is not null => PayoutLineStatus.Held,
            _ when row.AppointmentStatus == AppointmentStatus.Completed => PayoutLineStatus.Eligible,
            _ => PayoutLineStatus.ToReceive
        };

        return new PayoutStatementLine
        {
            AppointmentId = row.AppointmentId,
            AppointmentStartDateTime = row.AppointmentStartDateTime,
            AppointmentStatus = row.AppointmentStatus,
            Amount = row.Amount,
            Status = status,
            ClosingId = row.ClosingId,
            RefundedAfterCredit = credited && refunded,
            DebitClosingId = row.DebitClosingId
        };
    }
}
