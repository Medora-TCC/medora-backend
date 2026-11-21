using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;

namespace Medora.Application.UseCases.Admin.Jobs;

/// <summary>
/// Pede ao Worker que rode agora o job de verificação dos médicos, sem esperar o agendamento de hora em hora.
/// A API só publica o pedido; quem roda o job (e grava o resultado no log do worker) é o Worker.
/// </summary>
public class TriggerDoctorVerificationUseCase(IMessageBus messageBus, TimeProvider clock)
{
    public async Task<JobTriggerResponse> Execute(Guid requestedBy, CancellationToken ct)
    {
        var message = new TriggerJobMessage(
            Guid.NewGuid(),
            WorkerJobs.EnqueueExpiredVerifications,
            Force: true,
            requestedBy,
            clock.GetUtcNow().UtcDateTime);

        await messageBus.PublishAsync(QueueNames.JobTrigger, message, ct);

        return new JobTriggerResponse(message.MessageId, message.JobName, message.RequestedAt);
    }
}
