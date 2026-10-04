using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Medora.Application.DTOs.Payments;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Medora.Infrastructure.ExternalApis.Payments;

/// <summary>
/// Mercado Pago implementation of <see cref="IPaymentGateway"/> using the Payments REST API.
/// </summary>
/// <remarks>
/// Authorization reserves the amount (<c>capture=false</c>, valid for 5 days). Capture confirms the charge.
/// Cancelling a reservation and refunding a captured payment are different operations in Mercado Pago:
/// the first uses <c>PUT /v1/payments/{id}</c> with status cancelled, the second uses
/// <c>POST /v1/payments/{id}/refunds</c>.
/// </remarks>
public sealed class MercadoPagoGateway(HttpClient http, ILogger<MercadoPagoGateway> logger) : IPaymentGateway
{
    /// <summary>
    /// Configures a client for the Mercado Pago API.
    /// </summary>
    /// <param name="client">The client to configure.</param>
    /// <param name="options">The gateway options.</param>
    public static void ConfigureClient(HttpClient client, MercadoPagoOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.AccessToken))
            throw new InvalidOperationException("The Mercado Pago access token was not configured.");

        client.BaseAddress = new Uri(options.BaseUrl);
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.AccessToken);
    }

    /// <inheritdoc />
    public Task<PaymentResult> AuthorizeAsync(
        long appointmentId,
        decimal amount,
        string token,
        int installments,
        string paymentMethodId,
        string payerEmail)
    {
        if (amount <= 0)
            return Task.FromResult(Failure("The payment amount must be greater than zero."));

        if (installments <= 0)
            return Task.FromResult(Failure("The number of installments must be greater than zero."));

        var body = new JsonObject
        {
            ["transaction_amount"] = amount,
            ["token"] = token,
            ["description"] = $"Medora teleconsultation #{appointmentId}",
            ["installments"] = installments,
            ["payment_method_id"] = paymentMethodId,
            ["payer"] = new JsonObject { ["email"] = payerEmail },
            ["external_reference"] = appointmentId.ToString(CultureInfo.InvariantCulture),
            ["capture"] = false
        };

        // A new key per attempt: reusing one would replay an earlier declined answer for a new card.
        return SendAsync(HttpMethod.Post, "/v1/payments", body, Guid.NewGuid().ToString("N"));
    }

    /// <inheritdoc />
    public Task<PaymentResult> CaptureAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Put, PaymentPath(gatewayPaymentId),
            new JsonObject { ["capture"] = true }, $"capture-{gatewayPaymentId}");

    /// <inheritdoc />
    public Task<PaymentResult> CancelAuthorizationAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Put, PaymentPath(gatewayPaymentId),
            new JsonObject { ["status"] = "cancelled" }, $"cancel-{gatewayPaymentId}");

    /// <inheritdoc />
    public async Task<PaymentResult> RefundAsync(string gatewayPaymentId, string? reason = null)
    {
        // The Mercado Pago refund body has no reason field, so the reason is only logged.
        logger.LogInformation("Refunding Mercado Pago payment {PaymentId}. Reason: {Reason}", gatewayPaymentId, reason);

        var refund = await SendRawAsync(HttpMethod.Post, $"{PaymentPath(gatewayPaymentId)}/refunds",
            new JsonObject(), $"refund-{gatewayPaymentId}");

        if (refund.Error is not null)
            return Failure(refund.Error, gatewayPaymentId);

        // The refund response describes the refund, not the payment, so the payment is queried afterwards.
        return await GetStatusAsync(gatewayPaymentId);
    }

    /// <inheritdoc />
    public Task<PaymentResult> GetStatusAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Get, PaymentPath(gatewayPaymentId), null, null);

    private static string PaymentPath(string gatewayPaymentId) =>
        $"/v1/payments/{Uri.EscapeDataString(gatewayPaymentId)}";

    private async Task<PaymentResult> SendAsync(HttpMethod method, string path, JsonObject? body, string? idempotencyKey)
    {
        var response = await SendRawAsync(method, path, body, idempotencyKey);

        return response.Error is not null || response.Json is null
            ? Failure(response.Error ?? "Empty response from the payment gateway.")
            : MapPayment(response.Json);
    }

    private async Task<(JsonNode? Json, string? Error)> SendRawAsync(
        HttpMethod method, string path, JsonObject? body, string? idempotencyKey)
    {
        using var request = new HttpRequestMessage(method, path);

        if (idempotencyKey is not null)
            request.Headers.Add("X-Idempotency-Key", idempotencyKey);

        if (body is not null)
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");

        try
        {
            using var response = await http.SendAsync(request);
            var content = await response.Content.ReadAsStringAsync();

            JsonNode? json = null;
            if (!string.IsNullOrWhiteSpace(content))
            {
                try
                {
                    json = JsonNode.Parse(content);
                }
                catch (JsonException)
                {
                    // Non-JSON body: the HTTP status code decides below.
                }
            }

            if (response.IsSuccessStatusCode)
                return (json, null);

            var message = json?["message"]?.ToString() ?? response.ReasonPhrase ?? "Unknown error";
            logger.LogWarning("Mercado Pago {Method} {Path} failed with {StatusCode}: {Message}. Response: {Body}",
                method, path, (int)response.StatusCode, message, content.Length > 600 ? content[..600] : content);

            return (null, $"Payment gateway error ({(int)response.StatusCode}): {message}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Mercado Pago {Method} {Path} could not be completed.", method, path);
            return (null, "The payment gateway is unavailable.");
        }
    }

    private static PaymentResult MapPayment(JsonNode json)
    {
        var status = json["status"]?.ToString();
        var statusDetail = json["status_detail"]?.ToString();
        var captured = json["captured"]?.GetValue<bool>() ?? false;

        var mapped = status switch
        {
            "authorized" => PaymentStatus.Authorized,
            "approved" when captured => PaymentStatus.Captured,
            "approved" => PaymentStatus.Authorized,
            "pending" or "in_process" or "in_mediation" => PaymentStatus.Pending,
            "cancelled" => PaymentStatus.Cancelled,
            "refunded" or "charged_back" => PaymentStatus.Refunded,
            _ => PaymentStatus.Failed
        };

        var success = mapped is not PaymentStatus.Failed;

        return new PaymentResult(
            success,
            json["id"]?.ToString(),
            mapped,
            success ? null : $"Payment {status ?? "unknown"}: {statusDetail ?? "no detail"}",
            json["payment_method_id"]?.ToString(),
            json["card"]?["last_four_digits"]?.ToString());
    }

    private static PaymentResult Failure(string message, string? gatewayPaymentId = null) =>
        new(false, gatewayPaymentId, PaymentStatus.Failed, message);
}
