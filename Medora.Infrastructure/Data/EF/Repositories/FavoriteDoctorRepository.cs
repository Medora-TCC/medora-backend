using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

// lê pelo banco principal (não pela réplica): o app marca e já lê a lista de volta
public class FavoriteDoctorRepository(AppDbContext context) : IFavoriteDoctorRepository
{
    public Task<List<Guid>> ListDoctorIds(Guid patientId) =>
        context.FavoriteDoctors
            .AsNoTracking()
            .Where(f => f.PatientId == patientId && f.Doctor.Status == DoctorStatus.Approved)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => f.DoctorId)
            .ToListAsync();

    public Task<bool> Exists(Guid patientId, Guid doctorId) =>
        context.FavoriteDoctors.AnyAsync(f => f.PatientId == patientId && f.DoctorId == doctorId);

    public Task<bool> DoctorIsListed(Guid doctorId) =>
        context.Doctors.AnyAsync(d => d.Id == doctorId && d.Status == DoctorStatus.Approved);

    public async Task Add(FavoriteDoctor favorite) =>
        await context.FavoriteDoctors.AddAsync(favorite);

    public Task Remove(Guid patientId, Guid doctorId) =>
        context.FavoriteDoctors
            .Where(f => f.PatientId == patientId && f.DoctorId == doctorId)
            .ExecuteDeleteAsync();
}
