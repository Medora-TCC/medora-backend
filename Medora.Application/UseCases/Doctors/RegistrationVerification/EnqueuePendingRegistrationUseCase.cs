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

    /// <summary>
    /// Enfileira a primeira verificação dos cadastros pendentes e devolve quantos foram para a fila.
    /// </summary>
    /// <param name="force">
    /// Disparo manual pelo admin: não espera os 10 minutos para reenfileirar um cadastro pendente
    /// e também pega quem ficou pendente sem nunca ter sido enfileirado.
    /// </param>
    public async Task<int> ExecuteAsync(bool force, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var staleCutOff = force ? now : now - StaleAfter;
        var total = 0;

        while (true)
        {
            var ids = await repository.ClaimRegistrationsToEnqueueAsync(BatchSize, now, staleCutOff, force, ct);

            if (ids.Count == 0) break;

            await messageBus.PublishBatchAsync(
                QueueNames.DoctorRegistration,
                ids.Select(id => new DoctorRegistrationVerificationMessage(Guid.NewGuid(), id)),
                ct);

            total += ids.Count;
        }

        if (total > 0)
            logger.LogInformation("{Total} cadastros reenfileirados para a primeira verificação", total);

        return total;
    }
}