using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using Medora.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class DoctorEducation : IAuditable, ISoftDeletable
{
    public long Id { get; private set; }
    public Guid DoctorId { get; private set; }
    public Doctor Doctor { get; private set; } = null!;

    public EducationType Type { get; private set; }
    public string Institution { get; private set; } = string.Empty;
    public string Course { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }

    public bool IsOngoing => EndDate is null;

    private DoctorEducation() { }

    public static DoctorEducation Create(
        Guid doctorId, EducationType type, string institution, string course,
        DateOnly startDate, DateOnly? endDate, DateOnly today)
    {
        var education = new DoctorEducation { DoctorId = doctorId };
        education.Update(type, institution, course, startDate, endDate, today);
        return education;
    }

    public void Update(
        EducationType type, string institution, string course,
        DateOnly startDate, DateOnly? endDate, DateOnly today)
    {
        if (!Enum.IsDefined(type))
            throw new ArgumentException("Tipo de formação inválido.");

        if (string.IsNullOrWhiteSpace(institution))
            throw new ArgumentException("A instituição é obrigatória.");

        if (string.IsNullOrWhiteSpace(course))
            throw new ArgumentException("O curso é obrigatório.");

        var (start, end) = CareerPeriod.Normalize(startDate, endDate, today);

        Type = type;
        Institution = institution.Trim();
        Course = course.Trim();
        StartDate = start;
        EndDate = end;
    }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
