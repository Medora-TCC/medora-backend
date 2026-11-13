using Medora.Application.UseCases.Appointments.TeleConsentment;
using Medora.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IConsentTermQueries
{
    Task<ConsentTermDto?> GetCurrentTerm(ConsentTermType type);
}
