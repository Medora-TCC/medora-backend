using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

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
            .IsRequired(false)
            .HasConversion<string>()
            .HasMaxLength(100);

        builder.Property(d => d.SpecificDate)
            .IsRequired(false)
            .HasColumnType("date");

        builder.Property(d => d.WeekDay)
            .IsRequired(false)
            .HasConversion<int>();

        builder.Property(d => d.RecurrenceStartDate)
            .IsRequired(false)
            .HasColumnType("date");

        builder.Property(d => d.RecurrenceEndDate)
            .IsRequired(false)
            .HasColumnType("date");

        builder.Property(d => d.StartTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(d => d.EndTime)
            .HasColumnType("time")
            .IsRequired();

        builder.Property(d => d.SlotDurationMinutes)
            .IsRequired(false);

        builder.Property(d => d.TimeZoneId)
            .IsRequired()
            .HasMaxLength(64)
            .HasDefaultValue(DoctorSchedule.DefaultTimeZoneId);

        builder.Property(d => d.RuleType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.ToTable(t => t.HasCheckConstraint(
            "CK_DoctorSchedules_PontualOrRecurring",
            """
            ("SpecificDate" IS NOT NULL AND "WeekDay" IS NULL AND "RecurrenceStartDate" IS NULL)
            OR
            ("SpecificDate" IS NULL AND "WeekDay" IS NOT NULL AND "RecurrenceStartDate" IS NOT NULL)
            """));

        builder.HasIndex(d => new { d.DoctorId, d.RuleType });

        builder.HasOne(d => d.Doctor)
            .WithMany()
            .HasForeignKey(d => d.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
