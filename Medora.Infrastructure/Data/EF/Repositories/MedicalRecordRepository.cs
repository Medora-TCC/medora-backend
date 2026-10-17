using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class MedicalRecordRepository(AppDbContext context) : IMedicalRecordRepository
{
    public Task<MedicalRecord?> GetForFinalizationAsync(long id, CancellationToken cancellationToken) =>
        context.MedicalRecords
            .Include(mr => mr.Patient).ThenInclude(p => p.Person)
            .Include(mr => mr.Doctor).ThenInclude(d => d.Person)
            .Include(mr => mr.Doctor).ThenInclude(d => d.ProfessionalRegistration)
            .Include(mr => mr.Doctor).ThenInclude(d => d.RqeDoctors).ThenInclude(r => r.Specialty)
            .Include(mr => mr.Appointment)
            .FirstOrDefaultAsync(mr => mr.Id == id, cancellationToken);

    public Task<MedicalRecord?> GetByAppointmentIdAsync(long appointmentId, CancellationToken cancellationToken) =>
        context.MedicalRecords.FirstOrDefaultAsync(mr => mr.AppointmentId == appointmentId, cancellationToken);

    public async Task AddAsync(MedicalRecord record, CancellationToken cancellationToken) =>
        await context.MedicalRecords.AddAsync(record, cancellationToken);
}
