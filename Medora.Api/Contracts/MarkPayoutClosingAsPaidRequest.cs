namespace Medora.Api.Contracts;

public record MarkPayoutClosingAsPaidRequest(string PaymentReference, DateTimeOffset? PaidAt);
