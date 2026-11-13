using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class ProfilePhotoRepository(AppDbContext context) : IProfilePhotoRepository
{
    public Task<ProfilePhoto?> GetByUserId(Guid userId) =>
        context.ProfilePhotos.FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task Add(ProfilePhoto photo) =>
        await context.ProfilePhotos.AddAsync(photo);

    public void Remove(ProfilePhoto photo) =>
        context.ProfilePhotos.Remove(photo);

    public Task<Guid?> GetListedDoctorUserId(Guid doctorId) =>
        context.Doctors
            .AsNoTracking()
            .Where(d => d.Id == doctorId && d.Status == DoctorStatus.Approved)
            .Select(d => (Guid?)d.Person.UserId)
            .FirstOrDefaultAsync();

    public Task<Guid?> GetPatientUserId(Guid patientId) =>
        context.Patients
            .AsNoTracking()
            .Where(p => p.Id == patientId)
            .Select(p => (Guid?)p.Person.UserId)
            .FirstOrDefaultAsync();

    public Task<bool> DoctorAttendsPatient(Guid doctorUserId, Guid patientId) =>
        context.Appointments.AnyAsync(a => a.PatientId == patientId && a.Doctor.Person.UserId == doctorUserId);
}
