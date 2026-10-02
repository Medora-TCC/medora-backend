namespace Medora.Api.Configuration;

/// <summary>
/// Impede a aplicação de subir se <c>Signatures:PublicBaseUrl</c> estiver em http.
///
/// Essa URL é impressa no QR Code da receita, e o aplicativo do validador do ITI
/// acrescenta o código secreto nela antes de chamar. Aí não pode trafegar usando http.
/// </summary>
public static class PublicBaseUrlPolicy
{
    public const string Key = "Signatures:PublicBaseUrl";

    public static void Enforce(
        IConfiguration configuration, IHostEnvironment environment, ILogger logger)
    {
        var value = configuration[Key];

        if (environment.IsDevelopment())
        {
            if (!IsHttps(value))
            {
                logger.LogWarning(
                    "{Key} está como \"{Valor}\": o QR impresso apontará para http e o " +
                    "código secreto da receita trafegará em TEXTO CLARO na query string. " +
                    "Tolerado apenas no ambiente Development; fora dele a aplicação não sobe.",
                    Key, value ?? "(ausente)");
            }

            return;
        }

        if (!IsHttps(value))
        {
            throw new InvalidOperationException(
                $"{Key} precisa ser uma URL absoluta com esquema https fora do ambiente " +
                $"Development — o código secreto da receita viaja nessa URL e o " +
                $"redirecionamento do [RequireHttps] só age depois de ele já ter " +
                $"trafegado. Valor atual: \"{value ?? "(ausente)"}\".");
        }
    }

    private static bool IsHttps(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps;
}
