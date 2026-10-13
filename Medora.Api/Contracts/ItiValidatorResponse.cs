using System.Text.Json.Serialization;

namespace Medora.Api.Contracts;

public record ItiValidatorResponse(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("prescription")] ItiPrescription Prescription)
{
    public const string SpecVersion = "1.0.0";

    public static ItiValidatorResponse ForSingleFile(string url) =>
        new(SpecVersion, new ItiPrescription([new ItiSignatureFile(url)]));
}

public record ItiPrescription([property: JsonPropertyName("signatureFiles")] IReadOnlyList<ItiSignatureFile> SignatureFiles);

public record ItiSignatureFile([property: JsonPropertyName("url")] string Url);
