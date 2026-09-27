using Medora.Domain.Enums;
using Medora.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Models;

public class Doctor : IAuditable, ISoftDeletable
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid PersonId { get; set; }

    public Person Person { get; set; } = null!;

    public Address? Address { get; set; }

    public DoctorStatus Status { get; set; }

    public ICollection<ProfessionalRegistration> ProfessionalRegistration { get; set; } = new List<ProfessionalRegistration>();

    public ICollection<RqeDoctor> RqeDoctors { get; set; } = new List<RqeDoctor>();
    public DateTime? DeletedAt { get ; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
