using Medora.Application.UseCases.DoctorSchedule.CreateRecurringSchedule;
using Medora.Domain.Enums;

namespace Medora.Api.Tests.UseCases;

public class CreateRecurringScheduleInputValidatorTests
{
    private readonly CreateRecurringScheduleInputValidator _validator = new();

    private static CreateRecurringScheduleInput InputWith(
        List<WeeklyShiftInput>? shifts = null,
        int slotDurationMinutes = 30,
        string timeZoneId = "America/Sao_Paulo",
        DateOnly? recurrenceEndDate = null) =>
        new(
            UserId: Guid.NewGuid(),
            SlotDurationMinutes: slotDurationMinutes,
            RecurrenceStartDate: new DateOnly(2026, 1, 5),
            RecurrenceEndDate: recurrenceEndDate,
            TimeZoneId: timeZoneId,
            Shifts: shifts ??
            [
                new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(12, 0), AvailabilityType.InPerson)
            ]);

    [Fact]
    public void Accepts_ValidInput()
    {
        Assert.True(_validator.Validate(InputWith()).IsValid);
    }

    [Fact]
    public void Rejects_ShiftThatIsNotAnExactMultipleOfSlotDuration()
    {
        // 08:00-12:00 (4 horas x 60min = 240min), que não é múltiplo de 50
        var input = InputWith(slotDurationMinutes: 50);

        var result = _validator.Validate(input);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("múltiplo exato"));
    }

    [Fact]
    public void Rejects_OverlappingShiftsOnSameWeekDay()
    {
        var input = InputWith(
        [
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(12, 0), AvailabilityType.InPerson),
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(11, 0), new TimeOnly(14, 0), AvailabilityType.Online)
        ]);

        var result = _validator.Validate(input);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("sobrepostos"));
    }

    [Fact]
    public void Accepts_AdjacentShiftsOnSameWeekDay() // ou seja, se encostar sem se sobrepor
    {
        var input = InputWith(
        [
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(12, 0), AvailabilityType.InPerson),
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(12, 0), new TimeOnly(18, 0), AvailabilityType.Online)
        ]);

        Assert.True(_validator.Validate(input).IsValid);
    }

    [Fact]
    public void Accepts_SameHoursOnDifferentWeekDays()
    {
        var input = InputWith(
        [
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(12, 0), AvailabilityType.InPerson),
            new WeeklyShiftInput(DayOfWeek.Thursday, new TimeOnly(8, 0), new TimeOnly(12, 0), AvailabilityType.InPerson)
        ]);

        Assert.True(_validator.Validate(input).IsValid);
    }

    [Fact]
    public void Rejects_UnknownTimeZone()
    {
        var result = _validator.Validate(InputWith(timeZoneId: "Murucututu/BarrigaAmarela"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("Fuso horário desconhecido"));
    }

    [Fact]
    public void Rejects_EmptyShifts()
    {
        var result = _validator.Validate(InputWith([]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("ao menos um turno"));
    }

    [Fact]
    public void Rejects_ShiftEndingBeforeItStarts()
    {
        var input = InputWith(
        [
            new WeeklyShiftInput(DayOfWeek.Tuesday, new TimeOnly(12, 0), new TimeOnly(8, 0), AvailabilityType.InPerson)
        ]);

        Assert.False(_validator.Validate(input).IsValid);
    }

    [Fact]
    public void Rejects_RecurrenceEndBeforeStart()
    {
        var result = _validator.Validate(InputWith(recurrenceEndDate: new DateOnly(2026, 1, 1)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("anterior à inicial"));
    }

    [Fact]
    public void Rejects_NonPositiveSlotDuration()
    {
        Assert.False(_validator.Validate(InputWith(slotDurationMinutes: 0)).IsValid);
    }
}
