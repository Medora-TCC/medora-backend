using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Interfaces;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Medora.Infrastructure.Data.EF;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Address> Addresses { get; set; }

    public DbSet<Appointment> Appointments { get; set; }

    public DbSet<AppointmentIssue> AppointmentIssues { get; set; }

    public DbSet<AuditEntry> AuditEntries { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; }

    public DbSet<ConsentTerm> ConsentTerms { get; set; }

    public DbSet<Doctor> Doctors { get; set; }

    public DbSet<DoctorHealthInsurance> DoctorHealthInsurances { get; set; }

    public DbSet<DoctorSchedule> DoctorSchedules { get; set; }

    public DbSet<DoctorEducation> DoctorEducations { get; set; }
    public DbSet<DoctorExperience> DoctorExperiences { get; set; }

    public DbSet<DocumentMetadata> DocumentMetadata { get; set; }

    public DbSet<DocumentSignature> DocumentSignatures { get; set; }

    public DbSet<Foreigner> Foreigners { get; set; }

    public DbSet<HealthInsurance> HealthInsurances { get; set; }

    public DbSet<LegalGuardian> LegalGuardians { get; set; }

    public DbSet<MedicalRecord> MedicalRecords { get; set; }

    public DbSet<Notification> Notifications { get; set; }

    public DbSet<Patient> Patients { get; set; }

    public DbSet<Payment> Payments { get; set; }

    public DbSet<PayoutClosing> PayoutClosings { get; set; }

    public DbSet<PayoutClosingItem> PayoutClosingItems { get; set; }

    public DbSet<Person> People { get; set; }

    public DbSet<Prescription> Prescriptions { get; set; }

    public DbSet<ProfessionalRegistration> ProfessionalRegistrations { get; set; }

    public DbSet<Rate> Rates { get; set; }

    public DbSet<Role> Roles { get; set; }

    public DbSet<RqeDoctor> RqeDoctors { get; set; }

    public DbSet<Specialty> Specialties { get; set; }

    public DbSet<TeleAppointment> TeleAppointments { get; set; }

    public DbSet<User> Users { get; set; }

    public DbSet<UserConsent> UserConsents { get; set; }

    public DbSet<UserBackupCodes> UserRecoveryCodes { get; set; }
    
    public DbSet<WorkerEventLog> WorkerEventLogs => Set<WorkerEventLog>();

    public DbSet<FavoriteDoctor> FavoriteDoctors { get; set; }

    public DbSet<ProfilePhoto> ProfilePhotos { get; set; }

    public DbSet<PushDevice> PushDevices { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await PatientNotifications.AddAsync(this, cancellationToken);

        var entries = ChangeTracker.Entries<IAuditable>();

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(x => x.CreatedAt).CurrentValue = DateTime.UtcNow;
                entry.Property(x => x.UpdatedAt).CurrentValue = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(x => x.CreatedAt).IsModified = false;
                entry.Property(x => x.UpdatedAt).CurrentValue = DateTime.UtcNow;
            }
        }

        var softDeleteEntries = ChangeTracker.Entries<ISoftDeletable>();

        foreach (var entry in softDeleteEntries)
        {
            if (entry.State == EntityState.Deleted)
            {
                entry.State = EntityState.Modified;
                entry.Property(x => x.DeletedAt).CurrentValue = DateTime.UtcNow;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}