using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Medora.Application.Interfaces.Services.Communication;

namespace Medora.Infrastructure.Communication.Push;

/// <summary>
/// Manda o push pelo serviço do Expo (https://docs.expo.dev/push-notifications/sending-notifications/),
/// que entrega no Firebase (Android) e na Apple. O app pega o token com o expo-notifications.
/// </summary>
public class ExpoPushClient(HttpClient http) : IPushNotificationSender
{
    public const string BaseUrl = "https://exp.host/";

    // limite do Expo por requisição
    private const int MaxPerRequest = 100;

    public static void ConfigureClient(HttpClient client, string? accessToken)
    {
        client.BaseAddress = new Uri(BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(15);

        // só é exigido se a conta do Expo ligar "Enhanced push security"
        if (!string.IsNullOrWhiteSpace(accessToken))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public async Task<IReadOnlyList<PushDelivery>> SendAsync(IReadOnlyList<PushMessage> messages, CancellationToken cancellationToken = default)
    {
        var deliveries = new List<PushDelivery>(messages.Count);

        foreach (var chunk in messages.Chunk(MaxPerRequest))
            deliveries.AddRange(await SendChunk(chunk, cancellationToken));

        return deliveries;
    }

    private async Task<IReadOnlyList<PushDelivery>> SendChunk(PushMessage[] chunk, CancellationToken cancellationToken)
    {
        var body = chunk.Select(m => new ExpoMessage(
            m.Token,
            m.Title,
            m.Body,
            m.AppointmentId is null ? null : new Dictionary<string, object> { ["appointmentId"] = m.AppointmentId.Value }));

        try
        {
            using var response = await http.PostAsJsonAsync("--/api/v2/push/send", body, JsonOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return Fail(chunk, $"Expo respondeu {(int)response.StatusCode}.");

            var result = await response.Content.ReadFromJsonAsync<ExpoResponse>(JsonOptions, cancellationToken);
            var tickets = result?.Data ?? [];

            return chunk.Select((message, i) =>
            {
                var ticket = i < tickets.Count ? tickets[i] : null;

                if (ticket?.Status == "ok")
                    return new PushDelivery(message.Token, PushDeliveryStatus.Accepted, null);

                return ticket?.Details?.Error == "DeviceNotRegistered"
                    ? new PushDelivery(message.Token, PushDeliveryStatus.DeviceNotRegistered, ticket.Message)
                    : new PushDelivery(message.Token, PushDeliveryStatus.Failed, ticket?.Message ?? "Expo não devolveu o resultado.");
            }).ToList();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return Fail(chunk, $"Não foi possível falar com o Expo: {exception.Message}");
        }
    }

    private static List<PushDelivery> Fail(PushMessage[] chunk, string error) =>
        chunk.Select(m => new PushDelivery(m.Token, PushDeliveryStatus.Failed, error)).ToList();

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed record ExpoMessage(
        string To,
        string Title,
        string Body,
        Dictionary<string, object>? Data,
        string Sound = "default",
        string Priority = "high",
        string ChannelId = "default");

    private sealed record ExpoResponse(List<ExpoTicket>? Data);

    private sealed record ExpoTicket(string Status, string? Message, ExpoTicketDetails? Details);

    private sealed record ExpoTicketDetails(string? Error);
}
