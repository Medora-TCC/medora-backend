using System.Net;
using System.Text;
using Medora.Domain.Enums;
using Medora.Infrastructure.ExternalApis.Payments;
using Microsoft.Extensions.Logging.Abstractions;

namespace Medora.Api.Tests.External.Payments;

public class MercadoPagoGatewayTests
{
    [Fact]
    public async Task AuthorizeAsync_SendsReservationRequest_AndMapsAuthorized()
    {
        var handler = new StubHandler(HttpStatusCode.Created,
            """{"id":123,"status":"authorized","status_detail":"pending_capture","captured":false,"payment_method_id":"visa","card":{"last_four_digits":"5682"}}""");
        var gateway = CreateGateway(handler);

        var result = await gateway.AuthorizeAsync(10L, 250.00m, "tok", 1, "visa", "paciente@teste.com");

        Assert.True(result.Success);
        Assert.Equal(PaymentStatus.Authorized, result.Status);
        Assert.Equal("123", result.GatewayPaymentId);
        Assert.Equal("visa", result.CardBrand);
        Assert.Equal("5682", result.CardLastFour);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/v1/payments", handler.Path);
        Assert.Contains("\"capture\":false", handler.Body);
        Assert.Contains("paciente@teste.com", handler.Body);
        Assert.False(string.IsNullOrEmpty(handler.IdempotencyKey));
    }

    [Fact]
    public async Task AuthorizeAsync_WhenRejected_ReturnsFailed()
    {
        var handler = new StubHandler(HttpStatusCode.Created,
            """{"id":124,"status":"rejected","status_detail":"cc_rejected_other_reason"}""");

        var result = await CreateGateway(handler).AuthorizeAsync(10L, 250m, "tok", 1, "visa", "a@b.com");

        Assert.False(result.Success);
        Assert.Equal(PaymentStatus.Failed, result.Status);
        Assert.Contains("cc_rejected_other_reason", result.ErrorMessage);
    }

    [Fact]
    public async Task CaptureAsync_SendsCaptureTrue_AndMapsCaptured()
    {
        var handler = new StubHandler(HttpStatusCode.OK,
            """{"id":123,"status":"approved","status_detail":"accredited","captured":true}""");

        var result = await CreateGateway(handler).CaptureAsync("123");

        Assert.Equal(PaymentStatus.Captured, result.Status);
        Assert.Equal(HttpMethod.Put, handler.Method);
        Assert.Equal("/v1/payments/123", handler.Path);
        Assert.Contains("\"capture\":true", handler.Body);
    }

    [Fact]
    public async Task CancelAuthorizationAsync_SendsCancelledStatus()
    {
        var handler = new StubHandler(HttpStatusCode.OK, """{"id":123,"status":"cancelled"}""");

        var result = await CreateGateway(handler).CancelAuthorizationAsync("123");

        Assert.Equal(PaymentStatus.Cancelled, result.Status);
        Assert.Contains("\"status\":\"cancelled\"", handler.Body);
    }

    [Fact]
    public async Task RefundAsync_PostsRefund_ThenReadsPaymentStatus()
    {
        var handler = new StubHandler(HttpStatusCode.Created, """{"id":123,"status":"refunded"}""");

        var result = await CreateGateway(handler).RefundAsync("123", "PlatformFailure");

        Assert.Equal(PaymentStatus.Refunded, result.Status);
        Assert.Equal(["POST /v1/payments/123/refunds", "GET /v1/payments/123"], handler.Requests);
    }

    [Fact]
    public async Task GetStatusAsync_WhenApiReturnsError_ReturnsFailure()
    {
        var handler = new StubHandler(HttpStatusCode.NotFound, """{"message":"Payment not found"}""");

        var result = await CreateGateway(handler).GetStatusAsync("999");

        Assert.False(result.Success);
        Assert.Contains("404", result.ErrorMessage);
    }

    [Fact]
    public async Task GetStatusAsync_WhenNetworkFails_ReturnsUnavailable()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{}") { Throw = true };

        var result = await CreateGateway(handler).GetStatusAsync("123");

        Assert.False(result.Success);
        Assert.Equal("The payment gateway is unavailable.", result.ErrorMessage);
    }

    [Fact]
    public void ConfigureClient_WithoutAccessToken_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MercadoPagoGateway.ConfigureClient(new HttpClient(), new MercadoPagoOptions()));
    }

    private static MercadoPagoGateway CreateGateway(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.mercadopago.com") },
            NullLogger<MercadoPagoGateway>.Instance);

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
