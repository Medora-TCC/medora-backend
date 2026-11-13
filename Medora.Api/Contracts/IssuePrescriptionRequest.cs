using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record IssuePrescriptionRequest(string ContentText, int ValidForDays, SigningMode Mode = SigningMode.Automatic);
