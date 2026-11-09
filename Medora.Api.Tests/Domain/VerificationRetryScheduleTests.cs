using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class VerificationRetryScheduleTests
{
    private static readonly DateTime FirstInconclusiveAt = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NextAttemptAt_WhenEachAttemptRunsOnTime_FollowsExponentialScheduleThenEvery12Hours()
    {
        int[] expectedHours = [1, 3, 7, 15, 27, 39, 51, 63, 75, 87, 99];

        var now = FirstInconclusiveAt;
        var actualHours = new List<double>();

        foreach (var _ in expectedHours)
        {
            now = VerificationRetrySchedule.NextAttemptAt(FirstInconclusiveAt, now);
            actualHours.Add((now - FirstInconclusiveAt).TotalHours);
        }

        Assert.Equal(expectedHours.Select(h => (double)h), actualHours);
    }

    [Fact]
    public void NextAttemptAt_FitsEightAttemptsWithinThe72HourWindow()
    {
        var windowEnd = FirstInconclusiveAt.AddHours(72);
        var now = FirstInconclusiveAt;
        var attemptsInWindow = 0;

        while (true)
        {
            now = VerificationRetrySchedule.NextAttemptAt(FirstInconclusiveAt, now);
            if (now > windowEnd) break;
            attemptsInWindow++;
        }

        Assert.Equal(8, attemptsInWindow);
    }

    [Theory]
    [InlineData(0, 1)]       // o próprio primeiro inconclusivo
    [InlineData(1.6, 3)]     // tentativa de 1 h executada com atraso: o horário seguinte não desliza
    [InlineData(3, 7)]       // exatamente no horário: vai para o próximo
    [InlineData(20, 27)]     // worker parado, horários perdidos são pulados
    [InlineData(63, 75)]     // passadas as 72 h, a cada 12 h
    [InlineData(500, 507)]   // continua indefinidamente a cada 12 h (27 + 12 × 40)
    public void NextAttemptAt_IsAnchoredToFirstInconclusive(double hoursElapsed, int expectedHours)
    {
        var now = FirstInconclusiveAt.AddHours(hoursElapsed);

        var next = VerificationRetrySchedule.NextAttemptAt(FirstInconclusiveAt, now);

        Assert.Equal(FirstInconclusiveAt.AddHours(expectedHours), next);
    }
}
