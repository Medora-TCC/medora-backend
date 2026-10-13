using System.Net;
using System.Text;
using Medora.Domain.Enums;
using Medora.Infrastructure.ExternalApis.Payments;
using Microsoft.Extensions.Logging.Abstractions;

namespace Medora.Api.Tests.External.Payments;

public class MercadoPagoGatewayTests
{
    private const string ReservedOrder =
        """{"id":"ORD1","status":"action_required","status_detail":"waiting_capture","transactions":{"payments":[{"id":"PAY1","status":"action_required","status_detail":"waiting_capture","payment_method":{"id":"visa","type":"credit_card","installments":1}}]}}""";

    [Fact]
    public async Task AuthorizeAsync_CreatesManualCaptureOrder_AndMapsAuthorized()
    {
        var handler = new StubHandler(HttpStatusCode.Created, ReservedOrder);

        var result = await CreateGateway(handler).AuthorizeAsync(10L, 250.5m, "tok", 3, "visa", "paciente@teste.com");

        Assert.True(result.Success);
        Assert.Equal(PaymentStatus.Authorized, result.Status);
        Assert.Equal("ORD1", result.GatewayPaymentId);
        Assert.Equal("visa", result.CardBrand);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/v1/orders", handler.Path);
        Assert.Contains("\"capture_mode\":\"manual\"", handler.Body);
        Assert.Contains("\"total_amount\":\"250.50\"", handler.Body);
        Assert.Contains("\"installments\":3", handler.Body);
        Assert.Contains("paciente@teste.com", handler.Body);
        Assert.False(string.IsNullOrEmpty(handler.IdempotencyKey));
    }

    [Fact]
    public async Task AuthorizeAsync_WithPayerEmailOverride_UsesOverride()
    {
        var handler = new StubHandler(HttpStatusCode.Created, ReservedOrder);
        var options = new MercadoPagoOptions { PayerEmailOverride = "test@testuser.com" };

        await CreateGateway(handler, options).AuthorizeAsync(10L, 100m, "tok", 1, "visa", "paciente@teste.com");

        Assert.Contains("test@testuser.com", handler.Body);
        Assert.DoesNotContain("paciente@teste.com", handler.Body);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenOrderFails_ReturnsFailed()
    {
        var handler = new StubHandler(HttpStatusCode.Created,
            """{"id":"ORD2","status":"failed","status_detail":"rejected_other_reason","transactions":{"payments":[{"id":"PAY2","status":"failed","status_detail":"rejected_other_reason"}]}}""");

        var result = await CreateGateway(handler).AuthorizeAsync(10L, 250m, "tok", 1, "visa", "a@b.com");

        Assert.False(result.Success);
        Assert.Equal(PaymentStatus.Failed, result.Status);
        Assert.Contains("rejected_other_reason", result.ErrorMessage);
    }

    [Fact]
    public async Task CaptureAsync_PostsCapture_AndMapsCaptured()
    {
        var handler = new StubHandler(HttpStatusCode.OK,
            """{"id":"ORD1","status":"processed","status_detail":"accredited","transactions":{"payments":[{"id":"PAY1","status":"processed","status_detail":"accredited"}]}}""");

        var result = await CreateGateway(handler).CaptureAsync("ORD1");

        Assert.Equal(PaymentStatus.Captured, result.Status);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/v1/orders/ORD1/capture", handler.Path);
    }

    [Fact]
    public async Task CancelAuthorizationAsync_PostsCancel_AndMapsCancelled()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{"id":"ORD1","status":"canceled","status_detail":"canceled"}""");

        var result = await CreateGateway(handler).CancelAuthorizationAsync("ORD1");

        Assert.Equal(PaymentStatus.Cancelled, result.Status);
        Assert.Equal("/v1/orders/ORD1/cancel", handler.Path);
    }

    [Fact]
    public async Task RefundAsync_PostsRefund_ThenReadsOrderStatus()
    {
        var handler = new StubHandler(HttpStatusCode.Created, """{"id":"ORD1","status":"refunded","status_detail":"refunded"}""");

        var result = await CreateGateway(handler).RefundAsync("ORD1", "PlatformFailure");

        Assert.Equal(PaymentStatus.Refunded, result.Status);
        Assert.Equal(["POST /v1/orders/ORD1/refund", "GET /v1/orders/ORD1"], handler.Requests);
    }

    [Fact]
    public async Task GetStatusAsync_WhenApiReturnsError_ReturnsFailureWithApiMessage()
    {
        var handler = new StubHandler(HttpStatusCode.Unauthorized,
            """{"errors":[{"code":"invalid_credentials","message":"Test credentials are not supported"}]}""");

        var result = await CreateGateway(handler).GetStatusAsync("ORD1");

        Assert.False(result.Success);
        Assert.Contains("401", result.ErrorMessage);
        Assert.Contains("Test credentials are not supported", result.ErrorMessage);
    }

    [Fact]
    public async Task AuthorizeAsync_WhenDeclinedWithDetails_ExposesTheReason()
    {
        var handler = new StubHandler((HttpStatusCode)402,
            """{"errors":[{"code":"failed","message":"The following transactions failed","details":["PAY1: rejected_other_reason"]}]}""");

        var result = await CreateGateway(handler).AuthorizeAsync(10L, 250m, "tok", 1, "visa", "a@b.com");

        Assert.False(result.Success);
        Assert.Contains("402", result.ErrorMessage);
        Assert.Contains("rejected_other_reason", result.ErrorMessage);
    }

    [Fact]
    public async Task GetStatusAsync_WhenNetworkFails_ReturnsUnavailable()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}") { Throw = true };

        var result = await CreateGateway(handler).GetStatusAsync("ORD1");

        Assert.False(result.Success);
        Assert.Equal("The payment gateway is unavailable.", result.ErrorMessage);
    }

    [Fact]
    public void ConfigureClient_WithoutAccessToken_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MercadoPagoGateway.ConfigureClient(new HttpClient(), new MercadoPagoOptions()));
    }

    private static MercadoPagoGateway CreateGateway(StubHandler handler, MercadoPagoOptions? options = null) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.mercadopago.com") },
            NullLogger<MercadoPagoGateway>.Instance,
            options);

    private sealed class StubHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
    {
        public bool Throw { get; init; }
        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }
        public string Body { get; private set; } = string.Empty;
        public string? IdempotencyKey { get; private set; }
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (Throw)
                throw new HttpRequestException("network down");

            Method = request.Method;
            Path = request.RequestUri!.AbsolutePath;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
            IdempotencyKey = request.Headers.TryGetValues("X-Idempotency-Key", out var v) ? v.First() : null;
            Requests.Add($"{request.Method} {Path}");

            return new HttpResponseMessage(status)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
