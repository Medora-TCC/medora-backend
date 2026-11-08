using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

// lê pelo banco principal: marcar como lida e listar de novo precisa enxergar a mudança na hora
public class NotificationRepository(AppDbContext context) : INotificationRepository
{
    private IQueryable<Notification> Visible(Guid userId)
    {
        var now = DateTimeOffset.UtcNow;

        return context.Notifications.Where(n => n.UserId == userId && n.ScheduleFor <= now);
    }

    public Task<List<Notification>> ListVisible(Guid userId, int skip, int take) =>
        Visible(userId)
            .AsNoTracking()
            .OrderByDescending(n => n.ScheduleFor)
            .ThenByDescending(n => n.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

    public Task<int> CountUnread(Guid userId) =>
        Visible(userId).CountAsync(n => n.ReadAt == null);

    public Task<Notification?> GetVisible(Guid userId, long notificationId) =>
        Visible(userId).FirstOrDefaultAsync(n => n.Id == notificationId);

    public Task MarkAllRead(Guid userId)
    {
        var now = DateTimeOffset.UtcNow;

        return Visible(userId)
            .Where(n => n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now));
    }

    public Task<List<Notification>> ListDuePush(int take)
    {
        var now = DateTimeOffset.UtcNow;

        return context.Notifications
            .Where(n => n.Type == TypeNotification.Push
                        && n.Status == StatusNotification.Pending
                        && n.ScheduleFor <= now)
            .OrderBy(n => n.ScheduleFor)
            .Take(take)
            .ToListAsync();
    }
}
