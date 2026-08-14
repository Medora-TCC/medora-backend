using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.Tables;

public class DoctorScheduleConfiguration : IEntityTypeConfiguration<DoctorSchedule>
{
    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .UseIdentityColumn();

        builder.Property(d => d.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(100);

        builder.Property(d => d.SpecificDate)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(d => d.StartTime)
            .HasColumnType("time")
            .IsRequired();
        
        builder.Property(d => d.EndTime)
            .HasColumnType("time")
            .IsRequired();
        
        builder.Property(d => d.SlotDurationMinutes)
            .IsRequired();

        builder.Property(d => d.TimeZoneId)
            .IsRequired()
            .HasMaxLength(64)
            .HasDefaultValue(DoctorSchedule.DefaultTimeZoneId);

        builder.Property(d => d.RuleType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasOne(d => d.Doctor)
            .WithMany()
            .HasForeignKey(d => d.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
