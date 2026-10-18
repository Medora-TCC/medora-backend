using Medora.Application.Interfaces.Data.Dapper.Queries;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.EnqueueExpiredVerificationUseCase;

public class EnqueueExpiredVerificationUseCase(
    IDoctorVerificationRepository repository,
    IMessageBus messageBus,
    TimeProvider clock,
    ILogger<EnqueueExpiredVerificationUseCase> logger
)
{
    // Define o tamanho da querie (LIMIT BatchSize)
    private const int BatchSize = 500;

    // Define o tempo para a verificação ser considerada expirada
    private const int DaysForExpiratedVerification = -30;

    // Define o tempo para a verificação que está como Pending ser considerada travada, o que fará ser enviada novamente para verificação
    private const int DaysForStaleVerification = -7;


    public async Task ExecuteAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var cutOff = now.AddDays(DaysForExpiratedVerification);
        var staleCutOff = now.AddDays(DaysForStaleVerification);

        var total = 0;

        while (true)
        {
            var ids = await repository.GetExpiredDoctorVerification(BatchSize, cutOff, staleCutOff, now, ct);

            if (!ids.Any()) break;

            await messageBus.PublishBatchAsync(
                QueueNames.VerificationExpired, ids.Select(id => new VerificationExpiredMessage(Guid.NewGuid(), id)),
                ct);

            total += ids.Count();
        }

        logger.LogInformation("{Total}, verificações enfileiradas para verificação", total);
    }
}