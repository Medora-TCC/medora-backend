using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Payments;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.ExternalApis.Payments;

namespace Medora.Api.Tests.UseCases;

public class SettlePaymentOnCancellationUseCaseTests
{
    [Fact]
    public async Task Authorized_IsCancelledWithoutCharge()
    {
        var (useCase, payment, appointment) = await Create();

        await useCase.ExecuteAsync(appointment, RefundReason.PatientCancellation);

        Assert.Equal(PaymentStatus.Cancelled, payment.Status);
    }

    [Fact]
    public async Task Captured_IsRefundedWithReason()
    {
        var (useCase, payment, appointment) = await Create(capture: true);

        await useCase.ExecuteAsync(appointment, RefundReason.PatientCancellation);

        Assert.Equal(PaymentStatus.Refunded, payment.Status);
        Assert.Equal(RefundReason.PatientCancellation, payment.RefundReason);
        Assert.NotNull(payment.RefundedAt);
    }

    [Fact]
    public async Task WithoutPayment_DoesNothing()
    {
        var (useCase, _, appointment) = await Create(withPayment: false);

        await useCase.ExecuteAsync(appointment, RefundReason.PatientCancellation);
    }

    [Fact]
    public async Task WhenGatewayFails_ThrowsAndKeepsPayment()
    {
        var (useCase, payment, appointment) = await Create(gatewayPaymentId: "unknown");

        await Assert.ThrowsAsync<PaymentFailedException>(() =>
            useCase.ExecuteAsync(appointment, RefundReason.PatientCancellation));

        Assert.Equal(PaymentStatus.Authorized, payment.Status);
    }

    [Fact]
    public async Task AlreadyCancelledPayment_IsIgnored()
    {
        var (useCase, payment, appointment) = await Create();
        payment.Cancel();

        await useCase.ExecuteAsync(appointment, RefundReason.PatientCancellation);

        Assert.Equal(PaymentStatus.Cancelled, payment.Status);
    }

    [Fact]
    public void Appointment_AwaitingConfirmation_CanBeCancelled()
    {
        var appointment = Appointment.Schedule(
            Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(3), DateTimeOffset.UtcNow.AddDays(3).AddMinutes(30),
            AvailabilityType.Online, "America/Sao_Paulo");
        appointment.ChangeStatus(AppointmentStatus.AwaitingConfirmation);

        appointment.Cancel();

        Assert.Equal(AppointmentStatus.Canceled, appointment.Status);
    }

    private static async Task<(SettlePaymentOnCancellationUseCase UseCase, Payment Payment, Appointment Appointment)> Create(
        bool capture = false,
        bool withPayment = true,
        string? gatewayPaymentId = null)
    {
        var gateway = new FakePaymentGateway("success");
        var appointment = Appointment.Schedule(
            Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(3), DateTimeOffset.UtcNow.AddDays(3).AddMinutes(30),
            AvailabilityType.Online, "America/Sao_Paulo");

        var authorized = await gateway.AuthorizeAsync(1, 150m, "tok", 1, "visa", "a@b.com");
        var payment = Payment.CreateAuthorized(1, 150m, gatewayPaymentId ?? authorized.GatewayPaymentId, "visa", null);

        if (capture)
        {
            await gateway.CaptureAsync(authorized.GatewayPaymentId!);
            payment.Capture();
        }

        var repository = new StubRepository(withPayment ? payment : null);

        return (new SettlePaymentOnCancellationUseCase(gateway, repository), payment, appointment);
    }

    private sealed class StubRepository(Payment? payment) : IAppointmentRepository
    {
        public Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId) => Task.FromResult(payment);

        public Task AddAsync(Appointment appointment) => throw new NotSupportedException();

        public Task<Appointment?> GetByIdAsync(long appointmentId) => throw new NotSupportedException();

        public Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end) =>
            throw new NotSupportedException();

        public Task AddPaymentAsync(Payment payment) => throw new NotSupportedException();

        public Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId) => throw new NotSupportedException();

        public Task<List<Appointment>> GetAwaitingConfirmationPastDeadlineAsync(DateTimeOffset authorizedBefore, DateTimeOffset now) =>
            throw new NotSupportedException();
    }
}
