namespace Medora.Infrastructure.ExternalApis.Documenso;

public class DocumensoOptions
{
    public const string SectionName = "Documenso";

    public string BaseUrl { get; set; } = string.Empty;

    public string ApiKey { get; set; } = string.Empty;

    public string ServiceAccountEmail { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;
}
