namespace Medora.Application.UseCases.Payouts.Dtos;

/// <summary>
/// A completed teleconsultation that would enter the closing of the month.
/// </summary>
public record PayoutPreviewConsultation(long AppointmentId, DateTimeOffset AppointmentStartDateTime, decimal Amount);
