using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.Interfaces.Data.Dapper.Queries;

public interface IPaymentQueries
{
    Task<decimal> GetMonthRevenue(Guid doctorId, DateTimeOffset from, DateTimeOffset to);
}
