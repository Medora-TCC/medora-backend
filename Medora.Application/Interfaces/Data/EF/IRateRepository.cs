using Medora.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.EF;

public interface IRateRepository
{
    Task Upsert(Guid doctorId, Guid patientId, short ratePoint);
}
