using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Polly;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class RateRepository(AppDbContext context) : IRateRepository
{

    public async Task Upsert(Guid doctorId, Guid patientId, short ratePoint)
    {
        var rate = await context.Rates
            .FirstOrDefaultAsync(r => r.DoctorId == doctorId && r.PatientId == patientId);

        if (rate is null)
        {
            rate = new Rate { DoctorId = doctorId, PatientId = patientId };
            context.Rates.Add(rate);
        }

        rate.SetRatePoint(ratePoint);
    }
}
