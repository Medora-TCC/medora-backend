using Medora.Application.UseCases.Signatures.ReconcileSignatures;

namespace Medora.Worker.Workers;

public class SignatureReconciliationWorker : BackgroundService
{
    public static readonly TimeSpan DefaultInterval = TimeSpan.FromMinutes(2);

    private readonly ILogger<SignatureReconciliationWorker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly TimeSpan _interval;

    public SignatureReconciliationWorker(
        ILogger<SignatureReconciliationWorker> logger, IServiceProvider serviceProvider)
        : this(logger, serviceProvider, DefaultInterval) { }

    public SignatureReconciliationWorker(
        ILogger<SignatureReconciliationWorker> logger,
        IServiceProvider serviceProvider,
        TimeSpan interval)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _interval = interval;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker de reconciliação de assinaturas iniciado");

        using var timer = new PeriodicTimer(_interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                using var scope = _serviceProvider.CreateScope();

                try
                {
                    var useCase = scope.ServiceProvider.GetRequiredService<ReconcileSignaturesUseCase>();

                    await useCase.Execute(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Erro na reconciliação de assinaturas");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }

        _logger.LogInformation("Worker de reconciliação desligando...");
    }
}
