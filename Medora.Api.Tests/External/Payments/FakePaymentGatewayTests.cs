using Medora.Application.Interfaces.ExternalApis;
using Medora.Domain.Enums;
using Medora.Infrastructure.ExternalApis.Payments;

namespace Medora.Api.Tests.External.Payments;

public class FakePaymentGatewayTests
{
    private readonly IPaymentGateway _gateway = new FakePaymentGateway("success");

    [Fact]
    public async Task AuthorizeAsync_WithValidData_ReturnsAuthorizedStatus()
    {
        var result = await _gateway.AuthorizeAsync(1L, 250.00m, "test_token_success", 1, "visa", "paciente@teste.com");

        Assert.True(result.Success);
        Assert.Equal(PaymentStatus.Authorized, result.Status);
        Assert.NotNull(result.GatewayPaymentId);
    }

    [Fact]
    public async Task CaptureAsync_AfterAuthorization_ReturnsCapturedStatus()
    {
        var result = await _gateway.AuthorizeAsync(1L, 250.00m, "test_token", 1, "visa", "paciente@teste.com");
        var captureResult = await _gateway.CaptureAsync(result.GatewayPaymentId!);

        Assert.True(captureResult.Success);
        Assert.Equal(PaymentStatus.Captured, captureResult.Status);
    }

    [Fact]
    public async Task RefundAsync_AfterCapture_ReturnsRefundedStatus()
    {
        var authResult = await _gateway.AuthorizeAsync(1L, 250.00m, "test_token", 1, "visa", "paciente@teste.com");
        await _gateway.CaptureAsync(authResult.GatewayPaymentId!);

        var refundResult = await _gateway.RefundAsync(authResult.GatewayPaymentId!, "Customer request");

        Assert.True(refundResult.Success);
        Assert.Equal(PaymentStatus.Refunded, refundResult.Status);
    }

    [Fact]
    public async Task AuthorizeAsync_WithFailToken_ReturnsFailed()
    {
        var result = await _gateway.AuthorizeAsync(1L, 250.00m, "test_fail_token", 1, "visa", "paciente@teste.com");

        Assert.False(result.Success);
        Assert.Equal(PaymentStatus.Failed, result.Status);
    }
}
