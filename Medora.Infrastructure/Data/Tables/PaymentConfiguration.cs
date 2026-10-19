using System;
using System.Collections.Generic;
using System.Text;

using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medora.Infrastructure.Data.Tables;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(p => p.Id);

        builder.HasIndex(p => p.IdempotencyKey)
            .IsUnique();

        builder.HasIndex(p => p.GatewayPaymentId)
            .IsUnique()
            .HasFilter("\"GatewayPaymentId\" IS NOT NULL");

        builder.HasIndex(p => p.AppointmentId);

        builder.Property(p => p.Amount)
            .IsRequired()
            .HasPrecision(10, 2);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.Method)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.RefundReason)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.FailureReason)
            .HasMaxLength(255);

        builder.Property(p => p.GatewayPaymentId)
            .HasMaxLength(64);

        builder.Property(p => p.IdempotencyKey)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(p => p.CardBrand)
            .HasMaxLength(20);

        builder.Property(p => p.CardLastFour)
            .HasMaxLength(4);

        builder.Property(p => p.Installments)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(p => p.HoldReason)
            .HasMaxLength(500);

        builder.Ignore(p => p.IsHeld);

        builder.HasOne(p => p.Appointment)
            .WithMany()
            .HasForeignKey(p => p.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}