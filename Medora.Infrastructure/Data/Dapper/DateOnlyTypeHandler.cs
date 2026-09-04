using System.Data;
using Dapper;

namespace Medora.Infrastructure.Data.Dapper;

/// <summary>
/// O Dapper não sabe passar DateOnly como parâmetro ("The member ... of type System.DateOnly
/// cannot be used as a parameter value"), então convertemos para DateTime com DbType.Date.
/// Referência: https://github.com/DapperLib/Dapper/issues/1715#issuecomment-3562104646
/// </summary>
public class DateOnlyTypeHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.DbType = DbType.Date;
        parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }

    public override DateOnly Parse(object value) => value switch
    {
        DateOnly dateOnly => dateOnly,
        DateTime dateTime => DateOnly.FromDateTime(dateTime),
        _ => DateOnly.Parse((string)value)
    };
}

/// <summary>Mesmo problema do DateOnly, para colunas time.</summary>
public class TimeOnlyTypeHandler : SqlMapper.TypeHandler<TimeOnly>
{
    public override void SetValue(IDbDataParameter parameter, TimeOnly value)
    {
        parameter.DbType = DbType.Time;
        parameter.Value = value.ToTimeSpan();
    }

    public override TimeOnly Parse(object value) => value switch
    {
        TimeOnly timeOnly => timeOnly,
        TimeSpan timeSpan => TimeOnly.FromTimeSpan(timeSpan),
        DateTime dateTime => TimeOnly.FromDateTime(dateTime),
        _ => TimeOnly.Parse((string)value)
    };
}
