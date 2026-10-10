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
/// Mercado Pago implementation of <see cref="IPaymentGateway"/> using the Orders REST API.
/// </summary>
/// <remarks>
/// Authorization creates an order with <c>capture_mode=manual</c>, which reserves the amount for 5 days.
/// Capture confirms the charge, cancel releases the reservation and refund returns a captured charge.
/// The gateway payment identifier is the order identifier, since every later operation targets the order.
/// </remarks>
public sealed class MercadoPagoGateway(
    HttpClient http,
    ILogger<MercadoPagoGateway> logger,
    MercadoPagoOptions? options = null) : IPaymentGateway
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

        var value = amount.ToString("F2", CultureInfo.InvariantCulture);

        var body = new JsonObject
        {
            ["type"] = "online",
            ["processing_mode"] = "automatic",
            ["capture_mode"] = "manual",
            ["external_reference"] = appointmentId.ToString(CultureInfo.InvariantCulture),
            ["total_amount"] = value,
            ["payer"] = new JsonObject
            {
                // Development-only: the sandbox only accepts test payers.
                ["email"] = string.IsNullOrWhiteSpace(options?.PayerEmailOverride) ? payerEmail : options.PayerEmailOverride
            },
            ["transactions"] = new JsonObject
            {
                ["payments"] = new JsonArray(new JsonObject
                {
                    ["amount"] = value,
                    ["payment_method"] = new JsonObject
                    {
                        ["id"] = paymentMethodId,
                        ["type"] = "credit_card",
                        ["token"] = token,
                        ["installments"] = installments
                    }
                })
            }
        };

        // A new key per attempt: reusing one would replay an earlier declined answer for a new card.
        return SendAsync(HttpMethod.Post, "/v1/orders", body, Guid.NewGuid().ToString("N"));
    }

    /// <inheritdoc />
    public Task<PaymentResult> CaptureAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Post, $"{OrderPath(gatewayPaymentId)}/capture", null, $"capture-{gatewayPaymentId}");

    /// <inheritdoc />
    public Task<PaymentResult> CancelAuthorizationAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Post, $"{OrderPath(gatewayPaymentId)}/cancel", null, $"cancel-{gatewayPaymentId}");

    /// <inheritdoc />
    public async Task<PaymentResult> RefundAsync(string gatewayPaymentId, string? reason = null)
    {
        // The Mercado Pago refund request has no reason field, so the reason is only logged.
        logger.LogInformation("Refunding Mercado Pago order {OrderId}. Reason: {Reason}", gatewayPaymentId, reason);

        var refund = await SendRawAsync(HttpMethod.Post, $"{OrderPath(gatewayPaymentId)}/refund", null, $"refund-{gatewayPaymentId}");

        if (refund.Error is not null)
            return Failure(refund.Error, gatewayPaymentId);

        // The refund answer is not relied upon: the order is read back to get its real state.
        return await GetStatusAsync(gatewayPaymentId);
    }

    /// <inheritdoc />
    public Task<PaymentResult> GetStatusAsync(string gatewayPaymentId) =>
        SendAsync(HttpMethod.Get, OrderPath(gatewayPaymentId), null, null);

    private static string OrderPath(string gatewayPaymentId) =>
        $"/v1/orders/{Uri.EscapeDataString(gatewayPaymentId)}";

    private async Task<PaymentResult> SendAsync(HttpMethod method, string path, JsonObject? body, string? idempotencyKey)
    {
        var response = await SendRawAsync(method, path, body, idempotencyKey);

        return response.Error is not null || response.Json is null
            ? Failure(response.Error ?? "Empty response from the payment gateway.")
            : MapOrder(response.Json);
    }

    private async Task<(JsonNode? Json, string? Error)> SendRawAsync(
        HttpMethod method, string path, JsonObject? body, string? idempotencyKey)
    {
        using var request = new HttpRequestMessage(method, path);

        if (idempotencyKey is not null)
            request.Headers.Add("X-Idempotency-Key", idempotencyKey);

        if (method != HttpMethod.Get)
            request.Content = new StringContent(body?.ToJsonString() ?? string.Empty, Encoding.UTF8, "application/json");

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

            var message = ReadErrorMessage(json) ?? response.ReasonPhrase ?? "Unknown error";
            // The response body is not logged: it may carry payer data (LGPD data minimization).
            logger.LogWarning("Mercado Pago {Method} {Path} failed with {StatusCode}: {Message}",
                method, path, (int)response.StatusCode, message);

            return (null, $"Payment gateway error ({(int)response.StatusCode}): {message}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Mercado Pago {Method} {Path} could not be completed.", method, path);
            return (null, "The payment gateway is unavailable.");
        }
    }

    private static string? ReadErrorMessage(JsonNode? json)
    {
        var first = json?["errors"]?.AsArray().FirstOrDefault();
        var message = first?["message"]?.ToString() ?? json?["message"]?.ToString();

        // Declined payments come with the reason of each transaction in "details".
        if (first?["details"] is JsonArray details && details.Count > 0)
            message = $"{message} ({string.Join("; ", details.Select(detail => detail?.ToString()))})";

        return message;
    }

    private static PaymentResult MapOrder(JsonNode json)
    {
        var payment = json["transactions"]?["payments"]?.AsArray().FirstOrDefault();

        // The payment state is more precise than the order state when both are present.
        var status = (payment?["status"] ?? json["status"])?.ToString();
        var detail = (payment?["status_detail"] ?? json["status_detail"])?.ToString();

        var mapped = (status, detail) switch
        {
            ("action_required", "waiting_capture") => PaymentStatus.Authorized,
            ("processed", "partially_refunded") => PaymentStatus.Captured,
            ("processed", _) => PaymentStatus.Captured,
            ("refunded", _) => PaymentStatus.Refunded,
            ("canceled" or "cancelled" or "expired", _) => PaymentStatus.Cancelled,
            ("created" or "processing" or "in_process" or "pending" or "action_required", _) => PaymentStatus.Pending,
            _ => PaymentStatus.Failed
        };

        var success = mapped is not PaymentStatus.Failed;
        var method = payment?["payment_method"];

        return new PaymentResult(
            success,
            json["id"]?.ToString(),
            mapped,
            success ? null : $"Payment {status ?? "unknown"}: {detail ?? "no detail"}",
            method?["id"]?.ToString(),
            (method?["last_four_digits"] ?? payment?["card"]?["last_four_digits"])?.ToString());
    }

    private static PaymentResult Failure(string message, string? gatewayPaymentId = null) =>
        new(false, gatewayPaymentId, PaymentStatus.Failed, message);
}
