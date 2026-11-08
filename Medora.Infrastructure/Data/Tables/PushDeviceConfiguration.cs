using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class PushDeviceConfiguration : IEntityTypeConfiguration<PushDevice>
{
    public void Configure(EntityTypeBuilder<PushDevice> builder)
    {
        builder.ToTable("PushDevices");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .UseIdentityColumn();

        builder.Property(d => d.Token)
            .IsRequired()
            .HasMaxLength(PushDevice.MaxTokenLength);

        // um token é de um celular só; se outra conta entrar nele, a linha muda de dono
        builder.HasIndex(d => d.Token)
            .IsUnique();

        builder.HasIndex(d => d.UserId);

        builder.Property(d => d.Platform)
            .IsRequired()
            .HasMaxLength(10);

        builder.HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
