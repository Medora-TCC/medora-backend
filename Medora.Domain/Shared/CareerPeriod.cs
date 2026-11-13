using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Domain.Shared;

public static class CareerPeriod
{
    public static (DateOnly Start, DateOnly? End) Normalize(DateOnly start, DateOnly? end, DateOnly today)
    {
        var normalizedStart = new DateOnly(start.Year, start.Month, 1);
        var normalizedEnd = end is { } e ? new DateOnly(e.Year, e.Month, 1) : (DateOnly?)null;
        var currentMonth = new DateOnly(today.Year, today.Month, 1);

        if (normalizedStart > currentMonth)
            throw new ArgumentException("A data de início não pode ser no futuro.");

        if (normalizedEnd < normalizedStart)
            throw new ArgumentException("A data de término não pode ser anterior ao início.");

        return (normalizedStart, normalizedEnd);
    }
}