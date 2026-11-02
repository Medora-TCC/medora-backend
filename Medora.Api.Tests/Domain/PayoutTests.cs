using Medora.Application.UseCases.Payouts;
using Medora.Application.UseCases.Payouts.Queries;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class PayoutTests
{
    [Theory]
    [InlineData(PixKeyType.Cnpj, "11.222.333/0001-81", "11222333000181")]
    [InlineData(PixKeyType.Random, "1B1C6650-9E8F-420A-AC0F-A254DBC00318", "1b1c6650-9e8f-420a-ac0f-a254dbc00318")]
    public void PixKey_IsNormalized(PixKeyType type, string key, string expected)
    {
        Assert.Equal(expected, PixKeyRules.Normalize(type, key));
    }

    [Theory]
    [InlineData(PixKeyType.Cnpj, "11.111.111/1111-11")]
    [InlineData(PixKeyType.Cnpj, "11.222.333/0001-82")]
    [InlineData(PixKeyType.Random, "nao-e-uma-chave")]
    [InlineData(PixKeyType.Random, "")]
    public void PixKey_Invalid_IsRejected(PixKeyType type, string key)
    {
        Assert.Throws<ArgumentException>(() => PixKeyRules.Normalize(type, key));
    }

    [Fact]
    public void PixKey_Mask_HidesTheMiddle()
    {
        Assert.Equal("1122****0181", PixKeyRules.Mask("11222333000181"));
    }

    [Fact]
    public void Closing_TotalIsCreditsMinusDebits()
    {
        var closing = PayoutClosing.Create(
            Guid.NewGuid(),
            new DateOnly(2026, 10, 17),
            [PayoutClosingItem.Credit(1, 150m), PayoutClosingItem.Credit(2, 200m), PayoutClosingItem.Debit(3, 120m)]);

        Assert.Equal(230m, closing.TotalAmount);
        Assert.Equal(new DateOnly(2026, 10, 1), closing.ReferenceMonth);
        Assert.Equal(PayoutClosingStatus.PendingApproval, closing.Status);
    }

    [Fact]
    public void Closing_WithoutPositiveTotal_IsRejected()
    {
        Assert.Throws<InvalidOperationException>(() => PayoutClosing.Create(
            Guid.NewGuid(),
            new DateOnly(2026, 10, 1),
            [PayoutClosingItem.Credit(1, 100m), PayoutClosingItem.Debit(2, 150m)]));
    }

    [Fact]
    public void Closing_IsApprovedThenPaid()
    {
        var admin = Guid.NewGuid();
        var closing = PayoutClosing.Create(Guid.NewGuid(), new DateOnly(2026, 10, 1), [PayoutClosingItem.Credit(1, 150m)]);

        closing.Approve(admin);
        closing.MarkAsPaid(admin, DateTimeOffset.UtcNow, " E2E123 ");

        Assert.Equal(PayoutClosingStatus.Paid, closing.Status);
        Assert.Equal("E2E123", closing.PaymentReference);
        Assert.False(closing.CanBeDiscarded);
    }

    [Fact]
    public void Closing_CannotBePaidBeforeApproval()
    {
        var closing = PayoutClosing.Create(Guid.NewGuid(), new DateOnly(2026, 10, 1), [PayoutClosingItem.Credit(1, 150m)]);

        Assert.Throws<InvalidOperationException>(() => closing.MarkAsPaid(Guid.NewGuid(), DateTimeOffset.UtcNow, "E2E123"));
    }

    [Fact]
    public void Payment_OnlyCapturedCanBeHeld()
    {
        var payment = Payment.CreateAuthorized(1, 150m, "ORD1", "visa", "5682");

        Assert.Throws<InvalidOperationException>(() => payment.Hold("Paciente contestou", Guid.NewGuid()));

        payment.Capture();
        payment.Hold("Paciente contestou", Guid.NewGuid());

        Assert.True(payment.IsHeld);

        payment.ReleaseHold();

        Assert.False(payment.IsHeld);
        Assert.Null(payment.HoldReason);
    }

    [Fact]
    public void MonthEnd_IsMidnightOfNextMonthInBrasilia()
    {
        var end = PayoutRules.MonthEnd(new DateOnly(2026, 12, 15));

        Assert.Equal(new DateTimeOffset(2027, 1, 1, 3, 0, 0, TimeSpan.Zero), end);
        Assert.Equal(TimeSpan.Zero, end.Offset);
    }

    [Theory]
    [InlineData("2026-10", true)]
    [InlineData("2026-13", false)]
    [InlineData("10/2026", false)]
    [InlineData(null, false)]
    public void ParseMonth_AcceptsOnlyYearMonth(string? month, bool valid)
    {
        if (valid)
            Assert.Equal(new DateOnly(2026, 10, 1), PayoutRules.ParseMonth(month));
        else
            Assert.Throws<ArgumentException>(() => PayoutRules.ParseMonth(month));
    }

    [Theory]
    [InlineData(AppointmentStatus.Confirmed, PaymentStatus.Captured, false, null, PayoutLineStatus.ToReceive)]
    [InlineData(AppointmentStatus.Completed, PaymentStatus.Captured, false, null, PayoutLineStatus.Eligible)]
    [InlineData(AppointmentStatus.Completed, PaymentStatus.Captured, true, null, PayoutLineStatus.Held)]
    [InlineData(AppointmentStatus.Completed, PaymentStatus.Captured, false, PayoutClosingStatus.Approved, PayoutLineStatus.InClosing)]
    [InlineData(AppointmentStatus.Completed, PaymentStatus.Captured, false, PayoutClosingStatus.Paid, PayoutLineStatus.Paid)]
    [InlineData(AppointmentStatus.Absent, PaymentStatus.Refunded, false, null, PayoutLineStatus.Canceled)]
    [InlineData(AppointmentStatus.Completed, PaymentStatus.Refunded, false, PayoutClosingStatus.Paid, PayoutLineStatus.Paid)]
    public void ToLine_DerivesStatus(
        AppointmentStatus appointmentStatus,
        PaymentStatus paymentStatus,
        bool held,
        PayoutClosingStatus? closingStatus,
        PayoutLineStatus expected)
    {
        var line = PayoutRules.ToLine(new PayoutStatementRow
        {
            AppointmentStatus = appointmentStatus,
            PaymentStatus = paymentStatus,
            HeldAt = held ? DateTime.UtcNow : null,
            ClosingId = closingStatus is null ? null : 1,
            ClosingStatus = closingStatus,
            Amount = 150m
        });

        Assert.Equal(expected, line.Status);
        Assert.Equal(closingStatus is not null && paymentStatus == PaymentStatus.Refunded, line.RefundedAfterCredit);
    }
}
