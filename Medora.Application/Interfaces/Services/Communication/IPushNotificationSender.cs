namespace Medora.Application.Interfaces.Services.Communication;

public record PushMessage(string Token, string Title, string Body, long? AppointmentId);

public enum PushDeliveryStatus
{
    Accepted,
    DeviceNotRegistered,
    Failed
}

public record PushDelivery(string Token, PushDeliveryStatus Status, string? Error);

public interface IPushNotificationSender
{
    /// <summary>Envia as mensagens e devolve o resultado de cada token, na mesma ordem.</summary>
    Task<IReadOnlyList<PushDelivery>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken cancellationToken = default);
}
