using Medora.Application.Interfaces.Data.EF;
using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Infrastructure.Data.EF.Repositories;

public class UserRepository(AppDbContext context) : IUserRepository
{
    public async Task Register(User user)
    {
         await context.AddAsync(user);
    }
}
