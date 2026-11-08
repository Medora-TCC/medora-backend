using Medora.Domain.Models;

namespace Medora.Application.Interfaces.Data.EF;

public interface INotificationRepository
{
    /// <summary>Avisos já liberados do usuário, do mais recente para o mais antigo.</summary>
    Task<List<Notification>> ListVisible(Guid userId, int skip, int take);

    Task<int> CountUnread(Guid userId);

    Task<Notification?> GetVisible(Guid userId, long notificationId);

    Task MarkAllRead(Guid userId);

    /// <summary>Push que já pode sair (pendente e com a hora chegada), dos mais antigos primeiro.</summary>
    Task<List<Notification>> ListDuePush(int take);
}
