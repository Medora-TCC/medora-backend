using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class LegalGuardianRepository(AppDbContext context) : ILegalGuardianRepository
{
    public async Task Register(LegalGuardian legalGuardian)
    {
        await context.LegalGuardians.AddAsync(legalGuardian);
    }
}
