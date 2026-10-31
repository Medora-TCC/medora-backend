using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

internal class PersonRepository(AppDbContext context) : IPersonRepository
{
    public async Task Register(Person person)
    {
        await context.AddAsync(person);
    }

    public Task<Person?> GetPatientPersonByUserId(Guid userId) =>
        context.People
            .FirstOrDefaultAsync(p => p.UserId == userId && p.Patient != null);

    public Task<Person?> GetByUserId(Guid userId) =>
    context.People.FirstOrDefaultAsync(p => p.UserId == userId);

    public Task<Person?> GetByUserIdWithForeigner(Guid userId) =>
    context.People
        .Include(p => p.Foreigner)
        .FirstOrDefaultAsync(p => p.UserId == userId);
}
