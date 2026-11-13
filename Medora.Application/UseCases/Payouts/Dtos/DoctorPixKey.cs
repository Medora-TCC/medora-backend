using Medora.Domain.Enums;

namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// The Pix key where the doctor receives the payouts, with the middle hidden.
/// </summary>
public record DoctorPixKey(PixKeyType Type, string MaskedKey);
