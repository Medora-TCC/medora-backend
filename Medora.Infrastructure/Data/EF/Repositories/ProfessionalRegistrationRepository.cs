using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class ProfessionalRegistrationRepository(AppDbContext context) : IProfessionalRegistrationRepository
{
    public async Task Register(ProfessionalRegistration pr)
    {
        await context.AddAsync(pr);
    }

}
