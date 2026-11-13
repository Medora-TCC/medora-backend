using Medora.Application.UseCases.Payments;

namespace Medora.Api.BackgroundJobs;

/// <summary>
/// Expires, from time to time, the paid teleconsultations the doctor did not confirm in time.
/// It runs in the API, not in the Worker, because releasing the reservation needs the payment
/// gateway credentials, which only the API has.
/// </summary>
public class ConfirmationExpiryJob(
    ILogger<ConfirmationExpiryJob> logger,
    IServiceProvider serviceProvider,
    TimeProvider timeProvider) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                using var scope = serviceProvider.CreateScope();

                try
                {
                    var useCase = scope.ServiceProvider.GetRequiredService<ExpireUnconfirmedTeleconsultationsUseCase>();
                    var expired = await useCase.ExpireDue(timeProvider.GetUtcNow());

                    if (expired > 0)
                        logger.LogInformation("{Expired} teleconsulta(s) expirada(s) por falta de confirmação", expired);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    logger.LogError(exception, "Erro ao expirar teleconsultas não confirmadas");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
