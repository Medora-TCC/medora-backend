using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Payouts.Dtos;
using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Application.UseCases.Payouts;

/// <summary>
/// Lets the logged doctor see and change the Pix key where the payouts are sent.
/// </summary>
public class DoctorPixKeyUseCase(
    IPayoutRepository payoutRepository,
    CurrentDoctorHelper currentDoctor,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Gets the logged doctor's Pix key.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    /// <returns>The key, or null when not registered yet.</returns>
    public async Task<DoctorPixKey?> Get(Guid userId)
    {
        var doctor = await GetDoctor(userId);

        return doctor.PixKeyType is { } type && doctor.PixKey is { } key ? new DoctorPixKey(type, PixKeyRules.Mask(key)) : null;
    }

    /// <summary>
    /// Registers or replaces the logged doctor's Pix key.
    /// </summary>
    /// <param name="userId">The logged doctor's user identifier.</param>
    /// <param name="type">The key type.</param>
    /// <param name="key">The key as typed by the doctor.</param>
    public async Task<DoctorPixKey> Save(Guid userId, PixKeyType type, string key)
    {
        var doctor = await GetDoctor(userId);
        var normalized = PixKeyRules.Normalize(type, key);

        doctor.SetPixKey(type, normalized);
        await unitOfWork.CommitAsync();

        return new DoctorPixKey(type, PixKeyRules.Mask(normalized));
    }

    private async Task<Doctor> GetDoctor(Guid userId)
    {
        var doctorId = await currentDoctor.ResolveDoctorId(userId);

        return await payoutRepository.GetDoctorByIdAsync(doctorId)
               ?? throw new NotFoundException("Médico não encontrado.");
    }
}
