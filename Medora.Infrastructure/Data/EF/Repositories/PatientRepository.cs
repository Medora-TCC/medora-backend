using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class PatientRepository(AppDbContext context) : IPatientRepository
{
    public async Task Register(Patient patient)
    {
        await context.AddAsync(patient);
    }
}
