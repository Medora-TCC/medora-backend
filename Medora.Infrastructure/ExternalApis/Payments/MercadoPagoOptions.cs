namespace Medora.Infrastructure.ExternalApis.Payments;

/// <summary>
/// Settings for the Mercado Pago payment gateway.
/// </summary>
public sealed class MercadoPagoOptions
{
    /// <summary>
    /// The configuration section name.
    /// </summary>
    public const string SectionName = "PaymentGateway:MercadoPago";

    /// <summary>
    /// Gets or sets the access token. Must come from User Secrets or environment variables.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the API base address.
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.mercadopago.com";

    /// <summary>
    /// Gets or sets the request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>
    /// Gets or sets a payer e-mail that replaces the real one. Development only: the sandbox accepts test payers only.
    /// </summary>
    public string? PayerEmailOverride { get; set; }
}
