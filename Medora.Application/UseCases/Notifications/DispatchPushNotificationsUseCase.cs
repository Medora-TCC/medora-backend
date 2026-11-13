using Medora.Application.Interfaces.Data.EF;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Notifications;

/// <summary>
/// Manda como push os avisos cuja hora chegou (o Worker chama de tempos em tempos). Cada aviso sai uma vez
/// só: vira Sent se algum celular aceitou, ou Failed com o motivo. Celular desinstalado sai da tabela.
/// </summary>
public class DispatchPushNotificationsUseCase(
    INotificationRepository notificationRepository,
    IPushDeviceRepository pushDeviceRepository,
    IPushNotificationSender pushSender,
    IUnitOfWork unitOfWork)
{
    private const int BatchSize = 100;

    /// <returns>Quantos avisos foram processados nesta rodada.</returns>
    public async Task<int> Execute(CancellationToken cancellationToken = default)
    {
        var due = await notificationRepository.ListDuePush(BatchSize);

        if (due.Count == 0)
            return 0;

        var devices = await pushDeviceRepository.ListByUsers(due.Select(n => n.UserId).Distinct().ToList());
        var tokensByUser = devices.GroupBy(d => d.UserId).ToDictionary(g => g.Key, g => g.Select(d => d.Token).ToList());

        var messages = new List<PushMessage>();
        var owners = new List<int>();

        for (var i = 0; i < due.Count; i++)
        {
            foreach (var token in tokensByUser.GetValueOrDefault(due[i].UserId, []))
            {
                messages.Add(new PushMessage(token, due[i].Title, due[i].Content, due[i].AppointmentId));
                owners.Add(i);
            }
        }

        IReadOnlyList<PushDelivery> deliveries = messages.Count == 0 ? [] : await pushSender.SendAsync(messages, cancellationToken);

        var accepted = new HashSet<int>();
        var errors = new Dictionary<int, string>();
        var unregistered = new List<string>();

        for (var i = 0; i < deliveries.Count; i++)
        {
            switch (deliveries[i].Status)
            {
                case PushDeliveryStatus.Accepted:
                    accepted.Add(owners[i]);
                    break;
                case PushDeliveryStatus.DeviceNotRegistered:
                    unregistered.Add(deliveries[i].Token);
                    errors.TryAdd(owners[i], "Celular não está mais cadastrado.");
                    break;
                default:
                    errors.TryAdd(owners[i], deliveries[i].Error ?? "Falha ao enviar o push.");
                    break;
            }
        }

        for (var i = 0; i < due.Count; i++)
        {
            if (accepted.Contains(i))
                due[i].MarkAsSent();
            else
                due[i].MarkAsFailed(errors.GetValueOrDefault(i, "Nenhum celular com push ativo."));
        }

        await unitOfWork.CommitAsync(cancellationToken);

        if (unregistered.Count > 0)
            await pushDeviceRepository.RemoveTokens(unregistered);

        return due.Count;
    }
}
