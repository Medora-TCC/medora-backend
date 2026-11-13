using Medora.Domain.Enums;

namespace Medora.Api.Contracts;

public record SavePixKeyRequest(PixKeyType Type, string Key);
