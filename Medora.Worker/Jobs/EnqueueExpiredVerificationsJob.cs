using Medora.Application.Interfaces.Services;
using Medora.Application.UseCases.EnqueueExpiredVerificationUseCase;
using Quartz;

namespace Medora.Worker.Jobs;

[DisallowConcurrentExecution]
public class EnqueueExpiredVerificationsJob(
    EnqueueExpiredVerificationUseCase useCase,
    IWorkerEventLogger eventLogger,
    ILogger<EnqueueExpiredVerificationsJob> logger
    ) : IJob
{
    private const string JobKey = "[Job][EnqueueExpiredVerificationsJob]";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        var run = ManualJobRun.From(context, nameof(EnqueueExpiredVerificationsJob), eventLogger);
        logger.LogInformation("{JobKey} Iniciando job (manual: {Force})", JobKey, run.Force);

        try
        {
            var total = await useCase.ExecuteAsync(run.Force, cancellationToken);
            await run.CompletedAsync(total);
        }
        catch (Exception e)
        {
            logger.LogError(e, "{JobKey} Falha no job", JobKey);
            await run.FailedAsync(e);
            throw new JobExecutionException("Falha no Job") { RefireImmediately = false };
        }

        logger.LogInformation("{JobKey} Job finalizado", JobKey);
    }
}
