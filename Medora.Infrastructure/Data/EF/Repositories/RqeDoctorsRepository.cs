using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class RqeDoctorsRepository(AppDbContext context) : IRqeDoctorsRepository
{
    public async Task Register(RqeDoctor rqeDoctor)
    {
        await context.AddAsync(rqeDoctor);
    }
}
