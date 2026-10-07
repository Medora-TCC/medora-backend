using Medora.Application.Interfaces.Data.EF;
using Medora.Application.UseCases.Doctors.ChooseRqe.UpdateRqesRanked.dtos;
using Medora.Domain.Models;
using Microsoft.EntityFrameworkCore;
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

    public async Task UpdatePriorities(Guid userId, IReadOnlyList<long> orderedSpecialtyIds)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        var doctorRqes = context.RqeDoctors.Where(r => r.Doctor.Person.UserId == userId);

        await doctorRqes
            .Where(r => r.Priority != null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Priority, (short?)null));

        for (var i = 0; i < orderedSpecialtyIds.Count; i++)
        {
            var specialtyId = orderedSpecialtyIds[i];
            var priority = (short?)(i + 1);

            await doctorRqes
                .Where(r => r.SpecialtyId == specialtyId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Priority, priority));
        }

        await transaction.CommitAsync();
    }
}
