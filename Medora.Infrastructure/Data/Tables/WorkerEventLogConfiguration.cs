using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class WorkerEventLogConfiguration : IEntityTypeConfiguration<WorkerEventLog>
{
    public void Configure(EntityTypeBuilder<WorkerEventLog> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityAlwaysColumn();

        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.Source).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EventType).HasConversion<string>().HasMaxLength(50).IsRequired();
        builder.Property(x => x.Level).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(100);
        builder.Property(x => x.ErrorType).HasMaxLength(200);
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);
        builder.Property(x => x.StackTrace).HasColumnType("text");
        builder.Property(x => x.Properties).HasColumnType("jsonb");

        builder.HasIndex(x => x.CreatedAt).IsDescending();
        builder.HasIndex(x => new { x.EventType, x.CreatedAt });
        builder.HasIndex(x => x.DoctorId);
        builder.HasIndex(x => x.CorrelationId);
    }
}