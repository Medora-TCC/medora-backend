using System.Net;
using System.Net.Http.Json;

namespace Medora.Api.Tests.Controllers;

public class DiagnosticsControllerTests : IntegrationTestBase
{
    [Fact]
    public async Task Ping_WhenCalled_ReturnsPong()
    {
        var response = await Client.GetAsync("/api/diagnostics/ping");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<PingResponse>();
        Assert.NotNull(body);
        Assert.Equal("pong", body.Message);
    }
}

internal sealed record PingResponse(string Message, DateTime Timestamp);