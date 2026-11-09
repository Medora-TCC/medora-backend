using Medora.Application.UseCases.EnqueueExpiredVerificationUseCase;
using Quartz;

namespace Medora.Worker.Jobs;

[DisallowConcurrentExecution]
public class EnqueueExpiredVerificationsJob(
    EnqueueExpiredVerificationUseCase useCase,
    ILogger<EnqueueExpiredVerificationsJob> logger
    ) : IJob
{
    private const string JobKey = "[Job][EnqueueExpiredVerificationsJob]";
    
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        logger.LogInformation($"{JobKey} Iniciando job");

        try
        {
            await useCase.ExecuteAsync(cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"{JobKey} Falha no job");
            throw new JobExecutionException("Falha no Job") { RefireImmediately = false };
        }
        
        logger.LogInformation($"{JobKey} Job finalizado");
    }
}