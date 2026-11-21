using Medora.Application.Interfaces.Services;
using Medora.Application.UseCases.Doctors.RegistrationVerification;
using Quartz;

namespace Medora.Worker.Jobs;

[DisallowConcurrentExecution]
public class EnqueuePendingRegistrationsJob(
    EnqueuePendingRegistrationsUseCase useCase,
    IWorkerEventLogger eventLogger,
    ILogger<EnqueuePendingRegistrationsJob> logger
) : IJob
{
    private const string JobKey = "[Job][EnqueuePendingRegistrationsJob]";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        var run = ManualJobRun.From(context, nameof(EnqueuePendingRegistrationsJob), eventLogger);

        try
        {
            var total = await useCase.ExecuteAsync(run.Force, cancellationToken);
            await run.CompletedAsync(total);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"{JobKey} Falha no job");
            await run.FailedAsync(e);
            throw new JobExecutionException("Falha no Job") { RefireImmediately = false };
        }
    }
}
