using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class ProfileAndPushTests
{
    [Fact]
    public void ProfilePhoto_AcceptsOnlyJpegOrPngUpTo5Mb()
    {
        var user = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() => ProfilePhoto.Create(user, "k", "b", "image/gif", 100));
        Assert.Throws<ArgumentException>(() => ProfilePhoto.Create(user, "k", "b", "image/jpeg", ProfilePhoto.MaxSizeBytes + 1));

        var photo = ProfilePhoto.Create(user, "k", "b", "image/png", 100);

        Assert.Equal("image/png", photo.ContentType);
    }

    [Fact]
    public void PushDevice_MovesToTheLastAccountOnTheSamePhone()
    {
        var device = PushDevice.Register(Guid.NewGuid(), " ExponentPushToken[abc] ", "android");
        var otherAccount = Guid.NewGuid();

        device.MoveTo(otherAccount, "ExponentPushToken[abc]", "android");

        Assert.Equal(otherAccount, device.UserId);
        Assert.Equal("ExponentPushToken[abc]", device.Token);
    }

    [Fact]
    public void PushDevice_RejectsUnknownPlatform()
    {
        Assert.Throws<ArgumentException>(() => PushDevice.Register(Guid.NewGuid(), "ExponentPushToken[abc]", "windows"));
    }

    [Fact]
    public void Notification_ForUser_StartsPendingUnreadAndCanBeReadOnce()
    {
        var notification = Notification.ForUser(Guid.NewGuid(), "Consulta confirmada", "Texto", CategoryNotification.AppointmentConfirmed, 7);

        Assert.Equal(StatusNotification.Pending, notification.Status);
        Assert.Equal(TypeNotification.Push, notification.Type);
        Assert.Null(notification.ReadAt);

        notification.MarkAsRead();
        var firstRead = notification.ReadAt;
        notification.MarkAsRead();

        Assert.NotNull(firstRead);
        Assert.Equal(firstRead, notification.ReadAt);
    }

    [Fact]
    public void FavoriteDoctor_RequiresPatientAndDoctor()
    {
        Assert.Throws<ArgumentException>(() => FavoriteDoctor.Create(Guid.Empty, Guid.NewGuid()));
        Assert.Throws<ArgumentException>(() => FavoriteDoctor.Create(Guid.NewGuid(), Guid.Empty));
    }
}
