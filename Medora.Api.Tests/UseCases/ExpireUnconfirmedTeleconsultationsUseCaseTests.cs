using Medora.Application.ApplicationServices;
using Medora.Application.Caching;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Payments;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.ExternalApis.Payments;
using Microsoft.Extensions.Logging.Abstractions;

namespace Medora.Api.Tests.UseCases;

public class ExpireUnconfirmedTeleconsultationsUseCaseTests
{
    private static readonly DateTimeOffset Paid = new(2099, 5, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Deadline_IsThreeDaysAfterThePayment()
    {
        Assert.Equal(Paid.AddDays(3), ConfirmationDeadline.For(Paid, Paid.AddDays(10)));
    }

    [Fact]
    public void Deadline_NeverGoesBeyondTheStart()
    {
        Assert.Equal(Paid.AddDays(1), ConfirmationDeadline.For(Paid, Paid.AddDays(1)));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(1, true)]
    public void Deadline_HasPassed_FromTheExactMoment(int minutesFromDeadline, bool passed)
    {
        var now = Paid.AddDays(3).AddMinutes(minutesFromDeadline);

        Assert.Equal(passed, ConfirmationDeadline.HasPassed(Paid, Paid.AddDays(10), now));
    }

    [Fact]
    public async Task ExpireDue_ReleasesEachReservation_AndKeepsGoingWhenOneFails()
    {
        var gateway = new FakePaymentGateway("success");
        var released = await NewTeleconsultation(gateway, gatewayPaymentId: null);
        var failing = await NewTeleconsultation(gateway, gatewayPaymentId: "unknown");
        var unitOfWork = new CountingUnitOfWork();
        var repository = new StubRepository([released, failing]);

        var useCase = new ExpireUnconfirmedTeleconsultationsUseCase(
            repository,
            new SettlePaymentOnCancellationUseCase(gateway, repository),
            unitOfWork,
            new DoctorAvailabilityCache(new NoCacheRedis(), TimeProvider.System, new DoctorAvailabilityCacheOptions()),
            NullLogger<ExpireUnconfirmedTeleconsultationsUseCase>.Instance);

        var expired = await useCase.ExpireDue(DateTimeOffset.UtcNow);

        Assert.Equal(1, expired);
        Assert.Equal(1, unitOfWork.Commits);
        Assert.Equal(PaymentStatus.Cancelled, released.Payment.Status);
        Assert.Equal(CancellationReason.ConfirmationExpired, released.Appointment.CancellationReason);
        Assert.Equal(PaymentStatus.Authorized, failing.Payment.Status);
        Assert.Equal(AppointmentStatus.AwaitingConfirmation, failing.Appointment.Status);
    }

    private static async Task<(Appointment Appointment, Payment Payment)> NewTeleconsultation(
        FakePaymentGateway gateway, string? gatewayPaymentId)
    {
        var states = new AppointmentStateService();
        var appointment = Appointment.Schedule(
            Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(2), DateTimeOffset.UtcNow.AddDays(2).AddMinutes(30),
            AvailabilityType.Online, "America/Sao_Paulo");

        states.MoveToAwaitingPayment(appointment);
        states.MoveToAwaitingConfirmation(appointment);

        var authorized = await gateway.AuthorizeAsync(1, 150m, "tok", 1, "visa", "a@b.com");

        return (appointment, Payment.CreateAuthorized(1, 150m, gatewayPaymentId ?? authorized.GatewayPaymentId, "visa", null));
    }

    private sealed class CountingUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commits++;
            return Task.CompletedTask;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Attach<TEntity>(TEntity entity) where TEntity : class
        {
        }
    }

    // As consultas de teste não têm Id, então o pagamento sai na mesma ordem em que a expiração as percorre.
    private sealed class StubRepository(List<(Appointment Appointment, Payment Payment)> due) : IAppointmentRepository
    {
        private readonly Queue<Payment> _payments = new(due.Select(item => item.Payment));

        public Task<List<Appointment>> GetAwaitingConfirmationPastDeadlineAsync(DateTimeOffset authorizedBefore, DateTimeOffset now) =>
            Task.FromResult(due.Select(item => item.Appointment).ToList());

        public Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId) => Task.FromResult<Payment?>(_payments.Dequeue());

        public Task AddAsync(Appointment appointment) => throw new NotSupportedException();

        public Task<Appointment?> GetByIdAsync(long appointmentId) => throw new NotSupportedException();

        public Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end) =>
            throw new NotSupportedException();

        public Task AddPaymentAsync(Payment payment) => throw new NotSupportedException();

        public Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId) => throw new NotSupportedException();
    }
}
