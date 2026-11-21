using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;

namespace Medora.Application.UseCases.Admin.Jobs;

/// <summary>
/// Pede ao Worker que rode agora, sem esperar o agendamento, os dois jobs de verificação dos médicos:
/// a primeira verificação dos cadastros novos e a reverificação de quem já foi verificado.
/// A API só publica os pedidos; quem roda os jobs (e grava o resultado no log do worker) é o Worker.
/// </summary>
public class TriggerDoctorVerificationUseCase(IMessageBus messageBus, TimeProvider clock)
{
    private static readonly string[] Jobs =
    [
        WorkerJobs.EnqueuePendingRegistrations,
        WorkerJobs.EnqueueExpiredVerifications
    ];

    public async Task<JobTriggerResponse> Execute(Guid requestedBy, CancellationToken ct)
    {
        var correlationId = Guid.NewGuid();
        var requestedAt = clock.GetUtcNow().UtcDateTime;

        var messages = Jobs
            .Select(job => new TriggerJobMessage(Guid.NewGuid(), correlationId, job, Force: true, requestedBy, requestedAt))
            .ToList();

        await messageBus.PublishBatchAsync(QueueNames.JobTrigger, messages, ct);

        return new JobTriggerResponse(correlationId, Jobs, requestedAt);
    }
}
