using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorRepository(
    AppDbContext context) : IDoctorRepository
{
    public async Task Register(Doctor doctor)
    {
        await context.AddAsync(doctor);
    }

    public Task<Doctor?> GetByUserId(Guid userId) =>
    context.Doctors.FirstOrDefaultAsync(d => d.Person.UserId == userId);
}
