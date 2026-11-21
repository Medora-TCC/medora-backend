using Medora.Application.Dtos.Verification;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Application.UseCases.Admin.Jobs;
using Medora.Application.UseCases.Doctors.RegistrationVerification;
using Medora.Application.UseCases.EnqueueExpiredVerificationUseCase;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace Medora.Api.Tests.UseCases;

public class TriggerDoctorVerificationUseCaseTests
{
    private static readonly DateTime Now = new(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Trigger_PublishesForcedRequestForBothVerificationJobs()
    {
        var bus = new FakeBus();
        var adminId = Guid.NewGuid();
        var useCase = new TriggerDoctorVerificationUseCase(bus, new FixedClock(Now));

        var response = await useCase.Execute(adminId, CancellationToken.None);

        var messages = bus.Published.Select(p => Assert.IsType<TriggerJobMessage>(p.Message)).ToList();
        Assert.All(bus.Published, p => Assert.Equal(QueueNames.JobTrigger, p.Queue));
        Assert.Equal(
            [WorkerJobs.EnqueuePendingRegistrations, WorkerJobs.EnqueueExpiredVerifications],
            messages.Select(m => m.JobName));
        Assert.All(messages, m =>
        {
            Assert.True(m.Force);
            Assert.Equal(adminId, m.RequestedBy);
            Assert.Equal(response.RequestId, m.CorrelationId);
        });
        Assert.Equal(2, messages.Select(m => m.MessageId).Distinct().Count());
        Assert.Equal(messages.Select(m => m.JobName), response.JobNames);
        Assert.Equal(Now, response.RequestedAt);
    }

    [Fact]
    public async Task ScheduledRegistrationRun_WaitsTenMinutesAndSkipsNeverQueued()
    {
        var repository = new FakeRepository();

        await CreateRegistrations(repository).ExecuteAsync(force: false, CancellationToken.None);

        var call = repository.RegistrationCalls[0];
        Assert.Equal(Now.AddMinutes(-10), call.StaleCutoff);
        Assert.False(call.IncludeNeverQueued);
    }

    [Fact]
    public async Task ManualRegistrationRun_DoesNotWaitAndReturnsHowManyWereEnqueued()
    {
        var repository = new FakeRepository(registrations: [Guid.NewGuid()]);
        var bus = new FakeBus();

        var total = await CreateRegistrations(repository, bus).ExecuteAsync(force: true, CancellationToken.None);

        var call = repository.RegistrationCalls[0];
        Assert.Equal(Now, call.StaleCutoff);
        Assert.True(call.IncludeNeverQueued);
        Assert.Equal(1, total);
        Assert.Equal(QueueNames.DoctorRegistration, Assert.Single(bus.Published).Queue);
    }

    [Fact]
    public async Task ScheduledRun_WaitsSevenDaysAndSkipsNeverQueued()
    {
        var repository = new FakeRepository();

        await CreateEnqueue(repository).ExecuteAsync(force: false, CancellationToken.None);

        var call = repository.Calls[0];
        Assert.Equal(Now.AddDays(-7), call.StaleCutoff);
        Assert.False(call.IncludeNeverQueued);
    }

    [Fact]
    public async Task ManualRun_DoesNotWaitAndIncludesNeverQueued()
    {
        var repository = new FakeRepository();

        await CreateEnqueue(repository).ExecuteAsync(force: true, CancellationToken.None);

        var call = repository.Calls[0];
        Assert.Equal(Now, call.StaleCutoff);
        Assert.True(call.IncludeNeverQueued);
        Assert.Equal(Now.AddDays(-30), call.CutoffDate);
    }

    [Fact]
    public async Task ManualRun_ReturnsHowManyWereEnqueued()
    {
        var repository = new FakeRepository(expired: [Guid.NewGuid(), Guid.NewGuid()]);
        var bus = new FakeBus();

        var total = await CreateEnqueue(repository, bus).ExecuteAsync(force: true, CancellationToken.None);

        Assert.Equal(2, total);
        Assert.Equal(2, bus.Published.Count);
        Assert.All(bus.Published, p => Assert.Equal(QueueNames.VerificationExpired, p.Queue));
    }

    private static EnqueueExpiredVerificationUseCase CreateEnqueue(FakeRepository repository, FakeBus? bus = null) =>
        new(repository, bus ?? new FakeBus(), new FixedClock(Now), NullLogger<EnqueueExpiredVerificationUseCase>.Instance);

    private static EnqueuePendingRegistrationsUseCase CreateRegistrations(FakeRepository repository, FakeBus? bus = null) =>
        new(repository, bus ?? new FakeBus(), new FixedClock(Now), NullLogger<EnqueuePendingRegistrationsUseCase>.Instance);

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }

    private sealed class FakeBus : IMessageBus
    {
        public List<(string Queue, object? Message)> Published { get; } = [];

        public Task PublishAsync<T>(string queueName, T message, CancellationToken ct = default)
        {
            Published.Add((queueName, message));
            return Task.CompletedTask;
        }

        public Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, CancellationToken ct = default)
        {
            foreach (var message in messages)
                Published.Add((queueName, message));
            return Task.CompletedTask;
        }
    }

    // Devolve o lote informado na primeira chamada e vazio depois, como o banco faz após marcar os médicos.
    private sealed class FakeRepository(
        IReadOnlyCollection<Guid>? expired = null,
        IReadOnlyList<Guid>? registrations = null) : IDoctorVerificationRepository
    {
        public List<(DateTime CutoffDate, DateTime StaleCutoff, bool IncludeNeverQueued)> Calls { get; } = [];

        public List<(DateTime StaleCutoff, bool IncludeNeverQueued)> RegistrationCalls { get; } = [];

        public Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(int batchSize, DateTime cutoffDate,
            DateTime staleCutoff, DateTime now, bool includeNeverQueued, CancellationToken ct)
        {
            Calls.Add((cutoffDate, staleCutoff, includeNeverQueued));
            IReadOnlyCollection<Guid> batch = Calls.Count == 1 && expired is not null ? expired : [];
            return Task.FromResult(batch);
        }

        public Task<IReadOnlyList<Guid>> ClaimRegistrationsToEnqueueAsync(int batchSize, DateTime now,
            DateTime staleCutOff, bool includeNeverQueued, CancellationToken ct)
        {
            RegistrationCalls.Add((staleCutOff, includeNeverQueued));
            IReadOnlyList<Guid> batch = RegistrationCalls.Count == 1 && registrations is not null ? registrations : [];
            return Task.FromResult(batch);
        }

        public Task<DoctorVerificationData?> GetVerificationDataAsync(Guid id, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task SaveConclusiveResultAsync(Guid doctorId, DoctorStatus newStatus, DateTime now, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<InconclusiveVerificationResult?> SaveInconclusiveResultAsync(Guid doctorId, DateTime now,
            CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<Doctor?> GetForVerificationAsync(Guid doctorId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<DoctorVerificationStatusOutput?> GetStatusAsync(Guid userId, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
