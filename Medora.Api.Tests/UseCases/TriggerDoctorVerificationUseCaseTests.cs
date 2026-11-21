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
    public async Task Trigger_PublishesForcedJobRequestForTheAdmin()
    {
        var bus = new FakeBus();
        var adminId = Guid.NewGuid();
        var useCase = new TriggerDoctorVerificationUseCase(bus, new FixedClock(Now));

        var response = await useCase.Execute(adminId, CancellationToken.None);

        var (queue, payload) = Assert.Single(bus.Published);
        var message = Assert.IsType<TriggerJobMessage>(payload);
        Assert.Equal(QueueNames.JobTrigger, queue);
        Assert.Equal(WorkerJobs.EnqueueExpiredVerifications, message.JobName);
        Assert.True(message.Force);
        Assert.Equal(adminId, message.RequestedBy);
        Assert.Equal(message.MessageId, response.RequestId);
        Assert.Equal(Now, response.RequestedAt);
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
        var repository = new FakeRepository([Guid.NewGuid(), Guid.NewGuid()]);
        var bus = new FakeBus();

        var total = await CreateEnqueue(repository, bus).ExecuteAsync(force: true, CancellationToken.None);

        Assert.Equal(2, total);
        Assert.Equal(2, bus.Published.Count);
        Assert.All(bus.Published, p => Assert.Equal(QueueNames.VerificationExpired, p.Queue));
    }

    private static EnqueueExpiredVerificationUseCase CreateEnqueue(FakeRepository repository, FakeBus? bus = null) =>
        new(repository, bus ?? new FakeBus(), new FixedClock(Now), NullLogger<EnqueueExpiredVerificationUseCase>.Instance);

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
    private sealed class FakeRepository(IReadOnlyCollection<Guid>? firstBatch = null) : IDoctorVerificationRepository
    {
        public List<(DateTime CutoffDate, DateTime StaleCutoff, bool IncludeNeverQueued)> Calls { get; } = [];

        public Task<IReadOnlyCollection<Guid>> GetExpiredDoctorVerification(int batchSize, DateTime cutoffDate,
            DateTime staleCutoff, DateTime now, bool includeNeverQueued, CancellationToken ct)
        {
            Calls.Add((cutoffDate, staleCutoff, includeNeverQueued));
            IReadOnlyCollection<Guid> batch = Calls.Count == 1 && firstBatch is not null ? firstBatch : [];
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

        public Task<IReadOnlyList<Guid>> ClaimRegistrationsToEnqueueAsync(int batchSize, DateTime now,
            DateTime staleCutOff, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<DoctorVerificationStatusOutput?> GetStatusAsync(Guid userId, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
