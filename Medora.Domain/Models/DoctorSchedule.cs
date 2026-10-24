using Medora.Domain.Enums;
using Medora.Domain.Interfaces;

namespace Medora.Domain.Models;

/// <summary>
/// Regra de agenda do médico. Existe em duas formas:
/// <list type="bullet">
/// <item><description>Recorrente: WeekDay + RecurrenceStartDate/RecurrenceEndDate (ex.: "toda terça, 08-12, de jan a mar")</description></item>
/// <item><description>Pontual: SpecificDate (ex.: "dia 15/11, 14-18")</description></item>
/// </list>
/// RuleType diz se a regra abre (Available) ou fecha (Blocked) a faixa StartTime-EndTime.
/// Na leitura, a agenda do dia é a união das regras Available menos as faixas Blocked.
/// </summary>
public class DoctorSchedule : IAuditable, ISoftDeletable
{
    public long Id { get; }

    public Guid DoctorId { get; set; }

    public RuleType RuleType { get; private set; }

    public AvailabilityType? Type { get; private set; }

    public DateOnly? SpecificDate { get; private set; }

    public DayOfWeek? WeekDay { get; private set; }

    public DateOnly? RecurrenceStartDate { get; private set; }

    public DateOnly? RecurrenceEndDate { get; private set; }

    public TimeOnly StartTime { get; private set; }

    public TimeOnly EndTime { get; private set; }

    public int? SlotDurationMinutes { get; private set; }

    public string TimeZoneId { get; private set; } = DefaultTimeZoneId;

    public const string DefaultTimeZoneId = "America/Sao_Paulo";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public Doctor Doctor { get; set; } = null!;

    /// <summary>
    /// Disponibilidade recorrente / rotina (veja <see cref="DoctorSchedule"/>).
    /// </summary>
    public void SetRecurringAvailability(
        DayOfWeek weekDay,
        TimeOnly startTime,
        TimeOnly endTime,
        int slotDurationMinutes,
        DateOnly recurrenceStartDate,
        DateOnly? recurrenceEndDate,
        AvailabilityType type,
        string timeZoneId)
    {
        ValidateTimeRange(startTime, endTime);
        ValidateSlotDuration(slotDurationMinutes, startTime, endTime);
        ValidateTimeZone(timeZoneId);

        if (recurrenceEndDate is not null && recurrenceEndDate < recurrenceStartDate)
            throw new ArgumentException("Recurrence end date must not be before the start date.");

        RuleType = RuleType.Available;
        Type = type;
        WeekDay = weekDay;
        RecurrenceStartDate = recurrenceStartDate;
        RecurrenceEndDate = recurrenceEndDate;
        SpecificDate = null;
        StartTime = startTime;
        EndTime = endTime;
        SlotDurationMinutes = slotDurationMinutes;
        TimeZoneId = timeZoneId;
    }

    /// <summary>Disponibilidade específica: "No dia 15/11 das 14:00 às 18:00, online." Soma-se à recorrente do mesmo dia (veja <see cref="DoctorSchedule"/>).</summary>
    public void SetSpecificAvailability(
        DateOnly specificDate,
        TimeOnly startTime,
        TimeOnly endTime,
        int slotDurationMinutes,
        AvailabilityType type,
        string timeZoneId)
    {
        ValidateTimeRange(startTime, endTime);
        ValidateSlotDuration(slotDurationMinutes, startTime, endTime);
        ValidateTimeZone(timeZoneId);

        RuleType = RuleType.Available;
        Type = type;
        SpecificDate = specificDate;
        WeekDay = null;
        RecurrenceStartDate = null;
        RecurrenceEndDate = null;
        StartTime = startTime;
        EndTime = endTime;
        SlotDurationMinutes = slotDurationMinutes;
        TimeZoneId = timeZoneId;
    }

    /// <summary>Bloqueios pontuais: "No dia 15/11 das 10:00 às 11:00 não atendo." Remove a faixa de qualquer regra Available.
    /// Em casos de bloqueio recorrente (exemplo: "Não trabalho nas quartas"), é só não criar a regra de Available no dia da semana 
    /// (no caso do exemplo, quarta). 
    /// </summary>
    public void SetBlock(DateOnly specificDate, TimeOnly startTime, TimeOnly endTime, string timeZoneId)
    {
        ValidateTimeRange(startTime, endTime);
        ValidateTimeZone(timeZoneId);

        RuleType = RuleType.Blocked;
        Type = null;
        SpecificDate = specificDate;
        WeekDay = null;
        RecurrenceStartDate = null;
        RecurrenceEndDate = null;
        StartTime = startTime;
        EndTime = endTime;
        SlotDurationMinutes = null;
        TimeZoneId = timeZoneId;
    }

    /// <summary>
    /// Encerra a recorrência em lastDay. É assim que se "edita" um padrão de atendimento:
    /// encerra esta regra e cria outra a partir do dia seguinte.
    /// Exemplo: Se em Janeiro o médico define que vai atender de Janeiro até Julho das 8 horas até às 20 horas, mas em Março ele descobre que essa rotina
    /// é inviável, o "ALTERAR" dele encerra o padrão antigo <strong>(sem mudar o que ocorreu no passado)</strong>, e cria um novo padrão de atendimento.
    /// </summary>
    public void EndRecurrence(DateOnly lastDay)
    {
        if (WeekDay is null)
            throw new InvalidOperationException("Only recurring rules can be ended.");

        if (lastDay < RecurrenceStartDate)
            throw new ArgumentException("Last day must not be before the recurrence start date.");

        var today = TodayIn(TimeZoneId);

        if (lastDay < today)
            throw new ArgumentException("Last day must not be in the past.");

        RecurrenceEndDate = lastDay;
    }

    public bool OverlapsWith(DoctorSchedule other)
    {
        if (RuleType is not RuleType.Available || other.RuleType is not RuleType.Available)
            return false;

        var timesCross = StartTime < other.EndTime && other.StartTime < EndTime;

        return timesCross && ShareAnyDay(other);
    }

    private bool ShareAnyDay(DoctorSchedule other)
    {
        if (SpecificDate is { } date && other.SpecificDate is { } otherDate)
            return date == otherDate;

        if (SpecificDate is { } specific)
            return other.AppliesOn(specific);

        if (other.SpecificDate is { } otherSpecific)
            return AppliesOn(otherSpecific);

        var periodsCross = RecurrenceStartDate <= (other.RecurrenceEndDate ?? DateOnly.MaxValue)
                           && other.RecurrenceStartDate <= (RecurrenceEndDate ?? DateOnly.MaxValue);

        return WeekDay == other.WeekDay && periodsCross;
    }

    private bool AppliesOn(DateOnly date) =>
        WeekDay == date.DayOfWeek
        && RecurrenceStartDate <= date
        && (RecurrenceEndDate is null || date <= RecurrenceEndDate);

    private static DateOnly TodayIn(string timeZoneId)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone))
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(DefaultTimeZoneId);

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).DateTime);
    }

    private static void ValidateTimeRange(TimeOnly startTime, TimeOnly endTime)
    {
        if (startTime >= endTime)
            throw new ArgumentException("Start time must be before end time.");
    }

    private static void ValidateSlotDuration(int slotDurationMinutes, TimeOnly startTime, TimeOnly endTime)
    {
        if (slotDurationMinutes <= 0)
            throw new ArgumentException("Slot duration minutes must be greater than zero.");

        var windowMinutes = (endTime - startTime).TotalMinutes;
        if (windowMinutes % slotDurationMinutes != 0)
            throw new ArgumentException("Time window must be an exact multiple of the slot duration.");
    }

    private static void ValidateTimeZone(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            throw new ArgumentException("TimeZoneId must be provided.");
    }
}
