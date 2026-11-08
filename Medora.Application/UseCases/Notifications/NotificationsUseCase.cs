using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Notifications;

/// <summary>
/// Sino do app (avisos do usuário logado, do mais recente para o mais antigo) e cadastro do celular no push.
/// </summary>
public class NotificationsUseCase(
    INotificationRepository notificationRepository,
    IPushDeviceRepository pushDeviceRepository,
    IUnitOfWork unitOfWork)
{
    public const int MaxPageSize = 50;

    public async Task<NotificationListOutput> List(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var items = await notificationRepository.ListVisible(userId, (page - 1) * pageSize, pageSize);
        var unread = await notificationRepository.CountUnread(userId);

        return new NotificationListOutput(
            items.Select(n => new NotificationItemOutput(
                n.Id,
                n.Title,
                n.Content,
                n.Category.ToString(),
                n.AppointmentId,
                n.ScheduleFor,
                n.ReadAt is not null)).ToList(),
            unread);
    }

    public async Task MarkRead(Guid userId, long notificationId)
    {
        var notification = await notificationRepository.GetVisible(userId, notificationId)
            ?? throw new NotFoundException("Notificação não encontrada.");

        notification.MarkAsRead();
        await unitOfWork.CommitAsync();
    }

    public Task MarkAllRead(Guid userId) => notificationRepository.MarkAllRead(userId);

    /// <summary>
    /// Guarda o token do push deste celular. O mesmo celular em outra conta passa a ser só da conta nova.
    /// </summary>
    public async Task RegisterDevice(Guid userId, string token, string platform)
    {
        var device = await pushDeviceRepository.GetByToken(token.Trim());

        if (device is null)
            await pushDeviceRepository.Add(PushDevice.Register(userId, token, platform));
        else
            device.MoveTo(userId, token, platform);

        await unitOfWork.CommitAsync();
    }

    /// <summary>Tira o celular do push (logout ou o usuário desligou). Sem o token cadastrado, não faz nada.</summary>
    public Task UnregisterDevice(Guid userId, string token) =>
        pushDeviceRepository.RemoveToken(userId, token.Trim());
}

public record NotificationItemOutput(
    long Id,
    string Title,
    string Content,
    string Category,
    long? AppointmentId,
    DateTimeOffset CreatedAt,
    bool IsRead);

public record NotificationListOutput(IReadOnlyList<NotificationItemOutput> Items, int UnreadCount);
