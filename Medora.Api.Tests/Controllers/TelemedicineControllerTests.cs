namespace Medora.Api.Tests.Controllers;

public class TelemedicineControllerTests : IntegrationTestBase
{
    public record DefaultApiResponse<T>(string Message, T Data);

    public record ApiProblemDetails(
        string? Title,
        int? Status,
        string? Detail,
        string? Instance,
        Dictionary<string, string[]>? Errors
    );
}