using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TeleconsultationPrice)
            .HasPrecision(10, 2);

        builder.Property(x => x.PixKeyType)
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(x => x.PixKey)
            .HasMaxLength(77);

        builder.Property(d => d.VerificationDate);

        builder.Property(d => d.VerificationStatus)
            .HasMaxLength(50)
            .HasConversion<string>()
            .IsRequired();
        
        builder.Property(d => d.VerificationRejectionReason)
            .HasMaxLength(500);

        builder.Property(d => d.RegistrationCorrectionAttempts)
            .HasDefaultValue(0);

        builder.Property(d => d.Bio)
            .HasMaxLength(2000);
        builder.Property(d => d.Languages)
            .HasColumnType("text[]");

        builder.Property(d => d.AwaitingFirstVerification)
            .HasDefaultValue(false);

        builder.Property(d => d.LastQueuedVerificationAt);

        builder.Property(d => d.InconclusiveVerificationAttempts);

        builder.Property(d => d.FirstInconclusiveVerificationAt);

        builder.Property(d => d.NextVerificationAttemptAt);


        builder.HasOne(x => x.Person)
               .WithOne(x => x.Doctor)
               .HasForeignKey<Doctor>(x => x.PersonId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.ProfessionalRegistration)
            .WithOne(pr => pr.Doctor)
            .HasForeignKey(pr => pr.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(d => d.DeletedAt == null);
    }
}
