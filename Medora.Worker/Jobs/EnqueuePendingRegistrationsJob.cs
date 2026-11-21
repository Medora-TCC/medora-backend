using Medora.Application.UseCases.Doctors.RegistrationVerification;
using Quartz;

namespace Medora.Worker.Jobs;

[DisallowConcurrentExecution]
public class EnqueuePendingRegistrationsJob(
    EnqueuePendingRegistrationsUseCase useCase,
    ILogger<EnqueuePendingRegistrationsJob> logger
) : IJob
{
    private const string JobKey = "[Job][EnqueuePendingRegistrationsJob]";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = new CancellationToken())
    {
        try
        {
            await useCase.ExecuteAsync(cancellationToken);
        }
        catch (Exception e)
        {
            logger.LogError(e, $"{JobKey} Falha no job");
            throw new JobExecutionException("Falha no Job") { RefireImmediately = false };
        }
    }
}