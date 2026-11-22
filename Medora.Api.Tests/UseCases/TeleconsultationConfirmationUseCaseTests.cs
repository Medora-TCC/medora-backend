using Medora.Application.ApplicationServices;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Doctors.Dashboard.Dtos;
using Medora.Application.UseCases.Doctors.GetDoctorDetail;
using Medora.Application.UseCases.Doctors.ListDoctors;
using Medora.Application.UseCases.Doctors.Profile.GetCrm.Dtos;
using Medora.Application.UseCases.Doctors.SearchNearby;
using Medora.Application.UseCases.Doctors.Verification;
using Medora.Application.Caching;
using Medora.Application.Interfaces.Data;
using Medora.Application.UseCases.Payments;
using Medora.Application.Interfaces.ApplicationServices.Communication;
using Medora.Application.UseCases.Signatures.CollectSignature;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.ExternalApis.Payments;
using Microsoft.Extensions.Logging.Abstractions;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetProfessionalProfile;
using Medora.Application.UseCases.Doctors.Profile.ProfessionalProfile.GetPublicprofileMobile;

namespace Medora.Api.Tests.UseCases;

public class TeleconsultationConfirmationUseCaseTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid DoctorId = Guid.NewGuid();

    [Fact]
    public async Task Confirm_CapturesPayment_AndConfirmsAppointment()
    {
        var world = await World.CreateAsync();

        await world.UseCase.Confirm(UserId, 1);

        Assert.Equal(PaymentStatus.Captured, world.Payment.Status);
        Assert.Equal(AppointmentStatus.Confirmed, world.Appointment.Status);
        Assert.Equal(1, world.UnitOfWork.Commits);
        Assert.Single(world.Emails.ConfirmedAppointments);
    }

    [Fact]
    public async Task Reject_CancelsReservation_AndCancelsAppointment()
    {
        var world = await World.CreateAsync();

        await world.UseCase.Reject(UserId, 1);

        Assert.Equal(PaymentStatus.Cancelled, world.Payment.Status);
        Assert.Equal(AppointmentStatus.Canceled, world.Appointment.Status);
        Assert.Equal(1, world.UnitOfWork.Commits);
    }

    [Fact]
    public async Task Confirm_AfterDeadline_ReleasesReservation_AndExplainsWhy()
    {
        var world = await World.CreateAsync(now: DateTimeOffset.UtcNow.AddDays(4));

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => world.UseCase.Confirm(UserId, 1));

        Assert.Equal(ExpireUnconfirmedTeleconsultationsUseCase.ExpiredMessage, conflict.Message);
        Assert.Equal(PaymentStatus.Cancelled, world.Payment.Status);
        Assert.Equal(AppointmentStatus.Canceled, world.Appointment.Status);
        Assert.Equal(1, world.UnitOfWork.Commits);
    }

    [Fact]
    public async Task Confirm_WhenGatewayFails_ExplainsTheCaptureFailed()
    {
        var world = await World.CreateAsync(gatewayPaymentId: "unknown");

        var failure = await Assert.ThrowsAsync<PaymentFailedException>(() => world.UseCase.Confirm(UserId, 1));

        Assert.Equal(PaymentFailedException.CaptureFailed, failure.Message);
    }

    [Fact]
    public async Task Confirm_ByAnotherDoctor_ThrowsNotFound_AndKeepsPayment()
    {
        var world = await World.CreateAsync(loggedDoctorId: Guid.NewGuid());

        await Assert.ThrowsAsync<NotFoundException>(() => world.UseCase.Confirm(UserId, 1));

        Assert.Equal(PaymentStatus.Authorized, world.Payment.Status);
    }

    [Fact]
    public async Task Confirm_WhenNotAwaitingConfirmation_ThrowsConflict()
    {
        var world = await World.CreateAsync(awaitingConfirmation: false);

        await Assert.ThrowsAsync<ConflictException>(() => world.UseCase.Confirm(UserId, 1));
    }

    [Fact]
    public async Task Confirm_WhenGatewayFails_ThrowsPaymentFailed_AndKeepsState()
    {
        var world = await World.CreateAsync(gatewayPaymentId: "unknown");

        await Assert.ThrowsAsync<PaymentFailedException>(() => world.UseCase.Confirm(UserId, 1));

        Assert.Equal(PaymentStatus.Authorized, world.Payment.Status);
        Assert.Equal(AppointmentStatus.AwaitingConfirmation, world.Appointment.Status);
        Assert.Equal(0, world.UnitOfWork.Commits);
        Assert.Empty(world.Emails.ConfirmedAppointments);
    }

    private sealed class World
    {
        public required TeleconsultationConfirmationUseCase UseCase { get; init; }
        public required Appointment Appointment { get; init; }
        public required Payment Payment { get; init; }
        public required CountingUnitOfWork UnitOfWork { get; init; }
        public required StubEmailDispatcher Emails { get; init; }

        public static async Task<World> CreateAsync(
            Guid? loggedDoctorId = null,
            bool awaitingConfirmation = true,
            string? gatewayPaymentId = null,
            DateTimeOffset? now = null)
        {
            var gateway = new FakePaymentGateway("success");
            var states = new AppointmentStateService();

            var appointment = Appointment.Schedule(
                Guid.NewGuid(), DoctorId, DateTimeOffset.UtcNow.AddDays(3), DateTimeOffset.UtcNow.AddDays(3).AddMinutes(30),
                AvailabilityType.Online, "America/Sao_Paulo");

            var authorized = await gateway.AuthorizeAsync(1, 150m, "tok", 1, "visa", "a@b.com");
            var payment = Payment.CreateAuthorized(1, 150m, gatewayPaymentId ?? authorized.GatewayPaymentId, "visa", null);

            if (awaitingConfirmation)
            {
                states.MoveToAwaitingPayment(appointment);
                states.MoveToAwaitingConfirmation(appointment);
            }

            var unitOfWork = new CountingUnitOfWork();
            var repository = new StubRepository(appointment, payment);
            var emails = new StubEmailDispatcher();
            var expire = new ExpireUnconfirmedTeleconsultationsUseCase(
                repository,
                new SettlePaymentOnCancellationUseCase(gateway, repository),
                unitOfWork,
                new DoctorAvailabilityCache(new NoCacheRedis(), TimeProvider.System, new DoctorAvailabilityCacheOptions()),
                NullLogger<ExpireUnconfirmedTeleconsultationsUseCase>.Instance);
            var useCase = new TeleconsultationConfirmationUseCase(
                new CurrentDoctorHelper(new StubDoctorQueries(loggedDoctorId ?? DoctorId)),
                repository,
                new CapturePaymentUseCase(gateway, unitOfWork, states, repository, emails),
                new CancelPaymentAuthorizationUseCase(gateway, unitOfWork, states, repository),
                expire,
                new FixedTime(now ?? DateTimeOffset.UtcNow));

            return new World { UseCase = useCase, Appointment = appointment, Payment = payment, UnitOfWork = unitOfWork, Emails = emails };
        }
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

    private sealed class StubDoctorQueries(Guid doctorId) : IDoctorQueries
    {
        public Task<Guid?> GetDoctorIdByUserId(Guid userId) => Task.FromResult<Guid?>(doctorId);

        public Task<IReadOnlyList<DoctorProximityQuery>> GetDoctorsNearby(double latitude, double longitude, double radiusMeters) =>
            throw new NotSupportedException();

        public Task<List<DoctorListItemQuery>> ListDoctors(double? latitude, double? longitude, int maxResults) =>
            throw new NotSupportedException();

        public Task<DoctorDetailQuery?> GetDoctorDetail(Guid doctorId) => throw new NotSupportedException();

        public Task<ContextDoctor?> GetContextDoctorByUserId(Guid userId)
        {
            throw new NotImplementedException();
        }

        public Task<List<ProfessionalRegistrationItem>> GetProfessionalRegistrations(Guid doctorId)
        {
            throw new NotImplementedException();
        }

        public Task<PublicProfileResponse> GetPublicProfile(Guid doctorId)
        {
            throw new NotImplementedException();
        }

        public Task<PublicDoctorHeader?> GetPublicDoctorHeader(Guid doctorId)
        {
            throw new NotImplementedException();
        }

        public Task<List<AvailabilityType>> GetAvailableModalities(Guid doctorId)
        {
            throw new NotImplementedException();
        }

        public Task<PublicAddressItem?> GetDoctorAddress(Guid doctorId)
        {
            throw new NotImplementedException();
        }

        public Task<DoctorVerificationState?> GetVerificationState(Guid doctorId) => throw new NotSupportedException();
    }

    private sealed class StubRepository(Appointment appointment, Payment payment) : IAppointmentRepository
    {
        public Task<Appointment?> GetByIdAsync(long appointmentId) => Task.FromResult<Appointment?>(appointment);

        public Task<Payment?> GetPaymentByAppointmentIdAsync(long appointmentId) => Task.FromResult<Payment?>(payment);

        public Task AddAsync(Appointment appointment) => throw new NotSupportedException();

        public Task<List<Appointment>> GetActiveInRangeAsync(Guid doctorId, DateTimeOffset start, DateTimeOffset end) =>
            throw new NotSupportedException();

        public Task AddPaymentAsync(Payment payment) => throw new NotSupportedException();

        public Task<decimal?> GetDoctorTeleconsultationPriceAsync(Guid doctorId) => throw new NotSupportedException();

        public Task<List<Appointment>> GetAwaitingConfirmationPastDeadlineAsync(DateTimeOffset authorizedBefore, DateTimeOffset now) =>
            throw new NotSupportedException();
    }

    /// <summary>Guarda as consultas que receberam o aviso de confirmada; os outros emails não entram aqui.</summary>
    private sealed class StubEmailDispatcher : IEmailDispatcherService
    {
        public List<long> ConfirmedAppointments { get; } = [];

        public Task SendAppointmentConfirmedAsync(long appointmentId, string timeZoneId)
        {
            ConfirmedAppointments.Add(appointmentId);
            return Task.CompletedTask;
        }

        public Task SendVerificationEmailAsync(string userId, string email, MfaAction action) => throw new NotSupportedException();
        public Task SendNewLoginEmailAlert(string userEmail, string? deviceInfo, string? ipAddress) => throw new NotSupportedException();
        public Task SendDoctorVerificationApprovedAsync(string email, string doctorFullName, bool needsSpecialtyReview, string loginUrl) => throw new NotSupportedException();
        public Task SendDoctorVerificationRejectedAsync(string email, string doctorFullName, string reason, string? reviewUrl = null) => throw new NotSupportedException();
        public Task SendPrescriptionSignedAsync(PrescriptionEmailRecipient recipient, string bucketName, string signedObjectKey) => throw new NotSupportedException();
    }
}

internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class NoCacheRedis : IRedisService
{
    public Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null, CacheCondition? condition = CacheCondition.NotExists) => Task.FromResult(true);
    public Task<string?> GetAsync(string key) => Task.FromResult<string?>(null);
    public Task<bool> KeyExpireAsync(string key, TimeSpan expiry) => Task.FromResult(true);
    public Task<bool> KeyDeleteAsync(string key) => Task.FromResult(true);
    public Task RevokeAllAsync(string pattern) => Task.CompletedTask;
    public Task<string?[]> GetManyAsync(IReadOnlyList<string> keys) => Task.FromResult(new string?[keys.Count]);
    public Task SetManyAsync(IReadOnlyDictionary<string, string> values, TimeSpan? expiry = null) => Task.CompletedTask;
    public Task<long> KeyDeleteAsync(IReadOnlyList<string> keys) => Task.FromResult((long)keys.Count);
}
