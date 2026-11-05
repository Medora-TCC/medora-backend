using Medora.Domain.Interfaces;
using Medora.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DoctorExperience : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }
    public Guid DoctorId { get; private set; }
    public Doctor Doctor { get; private set; } = null!;

    public string Position { get; private set; } = string.Empty;
    public string Organization { get; private set; } = string.Empty;
    public string? Location { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? Description { get; private set; }

    public bool IsCurrent => EndDate is null;

    private const int MaxDescriptionLength = 1000;

    private DoctorExperience() { }

    public static DoctorExperience Create(
        Guid doctorId, string position, string organization, string? location,
        DateOnly startDate, DateOnly? endDate, string? description, DateOnly today)
    {
        var experience = new DoctorExperience { DoctorId = doctorId };
        experience.Update(position, organization, location, startDate, endDate, description, today);
        return experience;
    }

    public void Update(
        string position, string organization, string? location,
        DateOnly startDate, DateOnly? endDate, string? description, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(position))
            throw new ArgumentException("O cargo é obrigatório.");

        if (string.IsNullOrWhiteSpace(organization))
            throw new ArgumentException("O local de trabalho é obrigatório.");

        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (normalizedDescription?.Length > MaxDescriptionLength)
            throw new ArgumentException($"A descrição pode ter no máximo {MaxDescriptionLength} caracteres.");

        var (start, end) = CareerPeriod.Normalize(startDate, endDate, today);

        Position = position.Trim();
        Organization = organization.Trim();
        Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        StartDate = start;
        EndDate = end;
        Description = normalizedDescription;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
