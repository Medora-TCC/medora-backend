using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Application.UseCases.Doctors.Profile.Formation;

public static class MonthDate
{
    public static DateOnly Parse(string value, string fieldName) =>
        DateOnly.TryParseExact($"{value}-01", "yyyy-MM-dd", out var date)
            ? date
            : throw new ArgumentException($"{fieldName} inválida. Use o formato AAAA-MM.");

    public static DateOnly? ParseOptional(string? value, string fieldName) =>
        string.IsNullOrWhiteSpace(value) ? null : Parse(value, fieldName);
}