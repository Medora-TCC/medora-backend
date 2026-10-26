using System.Globalization;
using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Microsoft.Extensions.Configuration;

namespace Medora.Application.Helpers;

/// <summary>
/// Resolves the teleconsultation price: the doctor's own price, or the platform default when the doctor has none.
/// </summary>
public class TeleconsultationPriceHelper(IAppointmentRepository appointmentRepository, IConfiguration configuration)
{
    /// <summary>
    /// The configuration key holding the default price.
    /// </summary>
    public const string DefaultPriceKey = "Payment:DefaultTeleconsultationPrice";

    /// <summary>
    /// Gets the price to charge for a teleconsultation with the doctor.
    /// </summary>
    /// <param name="doctorId">The doctor identifier.</param>
    /// <returns>The price, always greater than zero.</returns>
    public async Task<decimal> Resolve(Guid doctorId)
    {
        var doctorPrice = await appointmentRepository.GetDoctorTeleconsultationPriceAsync(doctorId);

        return WithDefault(doctorPrice)
            ?? throw new ConflictException("O médico ainda não definiu o valor da teleconsulta.");
    }

    /// <summary>
    /// Gets the price shown for a doctor already loaded, the same one <see cref="Resolve"/> will charge.
    /// </summary>
    /// <param name="doctorPrice">The doctor's own price, if any.</param>
    /// <returns>The price, or null when neither the doctor nor the platform defines one.</returns>
    public decimal? WithDefault(decimal? doctorPrice)
    {
        if (doctorPrice is > 0)
            return doctorPrice.Value;

        if (decimal.TryParse(configuration[DefaultPriceKey], NumberStyles.Number, CultureInfo.InvariantCulture, out var defaultPrice)
            && defaultPrice > 0)
            return defaultPrice;

        return null;
    }
}
