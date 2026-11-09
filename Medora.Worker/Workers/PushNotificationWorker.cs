using Medora.Application.UseCases.Notifications;

namespace Medora.Worker.Workers;

/// <summary>
/// De tempos em tempos manda como push os avisos cuja hora chegou (confirmação, cancelamento, reembolso e
/// o lembrete 1 hora antes da consulta). Enquanto houver fila, segue sem esperar o próximo ciclo.
/// </summary>
public class PushNotificationWorker(ILogger<PushNotificationWorker> logger, IServiceProvider serviceProvider) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Worker de push iniciado");

        using var timer = new PeriodicTimer(Interval);

        try
        {
            do
            {
                try
                {
                    int processed;

                    do
                    {
                        using var scope = serviceProvider.CreateScope();
                        var useCase = scope.ServiceProvider.GetRequiredService<DispatchPushNotificationsUseCase>();

                        processed = await useCase.Execute(stoppingToken);

                        if (processed > 0)
                            logger.LogInformation("{Count} aviso(s) processado(s) no push", processed);
                    } while (processed > 0 && !stoppingToken.IsCancellationRequested);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Erro ao enviar push");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
        }

        logger.LogInformation("Worker de push desligando...");
    }
}
