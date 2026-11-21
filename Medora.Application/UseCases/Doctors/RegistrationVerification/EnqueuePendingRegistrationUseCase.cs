using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Microsoft.Extensions.Logging;

namespace Medora.Application.UseCases.Doctors.RegistrationVerification;

public class EnqueuePendingRegistrationsUseCase(
    IDoctorVerificationRepository repository,
    IMessageBus messageBus,
    TimeProvider clock,
    ILogger<EnqueuePendingRegistrationsUseCase> logger)
{
    private const int BatchSize = 100;

    private static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    public async Task ExecuteAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var staleCutOff = now - StaleAfter;
        var total = 0;

        while (true)
        {
            var ids = await repository.ClaimRegistrationsToEnqueueAsync(BatchSize, now, staleCutOff, ct);

            if (ids.Count == 0) break;

            await messageBus.PublishBatchAsync(
                QueueNames.DoctorRegistration,
                ids.Select(id => new DoctorRegistrationVerificationMessage(Guid.NewGuid(), id)),
                ct);

            total += ids.Count;
        }

        if (total > 0)
            logger.LogInformation("{Total} cadastros reenfileirados para a primeira verificação", total);
    }
}