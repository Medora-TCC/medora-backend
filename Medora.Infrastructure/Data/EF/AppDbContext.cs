using Medora.Application.Exceptions;
using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Interfaces;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Medora.Infrastructure.Data.EF;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
{
    private IDbContextTransaction? _currentTransaction;

    public DbSet<Address> Addresses { get; set; }

    public DbSet<Appointment> Appointments { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; }

    public DbSet<ConsentTerm> ConsentTerms { get; set; }

    public DbSet<Doctor> Doctors { get; set; }

    public DbSet<DoctorHealthInsurance> DoctorHealthInsurances { get; set; }

    public DbSet<DoctorSchedule> DoctorSchedules { get; set; }

    public DbSet<DocumentMetadata> DocumentMetadata { get; set; }

    public DbSet<Foreigner> Foreigners { get; set; }

    public DbSet<HealthInsurance> HealthInsurances { get; set; }

    public DbSet<LegalGuardian> LegalGuardians { get; set; }

    public DbSet<MedicalRecord> MedicalRecords { get; set; }

    public DbSet<Notification> Notifications { get; set; }

    public DbSet<Patient> Patients { get; set; }

    public DbSet<Payment> Payments { get; set; }

    public DbSet<Person> People { get; set; }

    public DbSet<Prescription> Prescriptions { get; set; }

    public DbSet<ProfessionalRegistration> ProfessionalRegistrations { get; set; }

    public DbSet<Role> Roles { get; set; }

    public DbSet<RqeDoctor> RqeDoctors { get; set; }

    public DbSet<Specialty> Specialties { get; set; }

    public DbSet<TeleAppointment> TeleAppointments { get; set; }

    public DbSet<User> Users { get; set; }

    public DbSet<UserConsent> UserConsents { get; set; }

    public DbSet<UserRecoveryCode> UserRecoveryCodes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    void IUnitOfWork.Attach<TEntity>(TEntity entity) => Attach(entity);

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_currentTransaction != null)
        {
            throw new InvalidOperationException("Uma transação já está em andamento.");
        }

        _currentTransaction = await Database.BeginTransactionAsync(cancellationToken);
    }
    
    public async Task<bool> CommitAsync()
    {
        bool success;

        try
        {
            success = await SaveChangesAsync() > 0;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               {
                   SqlState: PostgresErrorCodes.UniqueViolation,
                   ConstraintName: AppointmentConfiguration.UniqueActiveSlotIndex
               })
        {
            throw new ConflictException("Esse horário acabou de ser preenchido. Escolha outro.");
        }

        if (_currentTransaction != null)
        {
            try
            {
                await _currentTransaction.CommitAsync();
            }
            finally
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }

        return success;
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.RollbackAsync(cancellationToken);
            }
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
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

        return base.SaveChangesAsync(cancellationToken);
    }
}