using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.EF;

public interface IDoctorEducationRepository
{
    Task Add(DoctorEducation education);
    Task<DoctorEducation?> GetById(long id);
    void Remove(DoctorEducation education);
}