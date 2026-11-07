using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class DoctorEducationRepository(AppDbContext context) : IDoctorEducationRepository
{
    public async Task Add(DoctorEducation education) =>
        await context.DoctorEducations.AddAsync(education);

    public Task<DoctorEducation?> GetById(long id) =>
        context.DoctorEducations.FirstOrDefaultAsync(e => e.Id == id);

    public void Remove(DoctorEducation education) =>
        context.DoctorEducations.Remove(education);
}