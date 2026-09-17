using Medora.Domain.Enums;
using Medora.Domain.Models;

namespace Medora.Api.Tests.Domain;

public class AppointmentTests
{
    private const string TimeZoneId = "America/Sao_Paulo";

    private static readonly Guid PatientId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid DoctorId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static Appointment Scheduled()
    {
        var start = DateTimeOffset.UtcNow.AddDays(7);

        return Appointment.Schedule(PatientId, DoctorId, start, start.AddMinutes(30), AvailabilityType.InPerson, TimeZoneId);
    }

    [Fact]
    public void Schedule_StartsAsScheduled_AndNormalizesToUtc()
    {
        var start = new DateTimeOffset(2099, 5, 10, 9, 0, 0, TimeSpan.FromHours(-3));

        var appointment = Appointment.Schedule(PatientId, DoctorId, start, start.AddMinutes(30), AvailabilityType.Online, TimeZoneId);

        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(PatientId, appointment.PatientId);
        Assert.Equal(DoctorId, appointment.DoctorId);
        Assert.Equal(AvailabilityType.Online, appointment.Type);
        Assert.Equal(TimeZoneId, appointment.TimeZoneId);
        Assert.Equal(TimeSpan.Zero, appointment.StartDateTime.Offset);
        Assert.Equal(new DateTimeOffset(2099, 5, 10, 12, 0, 0, TimeSpan.Zero), appointment.StartDateTime);
    }

    [Theory]
    [InlineData("início no passado", -1, 30, AvailabilityType.InPerson, TimeZoneId)]
    [InlineData("fim não posterior ao início", 60, 0, AvailabilityType.InPerson, TimeZoneId)]
    [InlineData("modalidade indefinida", 60, 30, AvailabilityType.Any, TimeZoneId)]
    [InlineData("fuso desconhecido", 60, 30, AvailabilityType.InPerson, "Marte/Olympus")]
    public void Schedule_Rejects(string reason, int startOffsetMinutes, int durationMinutes, AvailabilityType type, string timeZoneId)
    {
        var start = DateTimeOffset.UtcNow.AddMinutes(startOffsetMinutes);

        var exception = Record.Exception(() =>
            Appointment.Schedule(PatientId, DoctorId, start, start.AddMinutes(durationMinutes), type, timeZoneId));

        Assert.True(exception is ArgumentException, $"deveria recusar: {reason}");
    }

    [Fact]
    public void Confirm_MovesScheduledToConfirmed()
    {
        var appointment = Scheduled();

        appointment.Confirm();

        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Complete_AcceptsScheduledAndConfirmed(bool confirmFirst)
    {
        var appointment = Scheduled();

        if (confirmFirst)
            appointment.Confirm();

        appointment.Complete();

        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
    }

    [Fact]
    public void MarkAbsent_AcceptsConfirmed()
    {
        var appointment = Scheduled();
        appointment.Confirm();

        appointment.MarkAbsent();

        Assert.Equal(AppointmentStatus.Absent, appointment.Status);
    }

    [Fact]
    public void Transitions_AreIdempotent()
    {
        var appointment = Scheduled();

        appointment.Confirm();
        appointment.Confirm();
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);

        appointment.Cancel();
        appointment.Cancel();
        Assert.Equal(AppointmentStatus.Canceled, appointment.Status);
    }

    [Theory]
    [InlineData(AppointmentStatus.Canceled, AppointmentStatus.Confirmed)]
    [InlineData(AppointmentStatus.Canceled, AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Completed, AppointmentStatus.Canceled)]
    [InlineData(AppointmentStatus.Completed, AppointmentStatus.Absent)]
    [InlineData(AppointmentStatus.Absent, AppointmentStatus.Canceled)]
    public void Transitions_OutOfAFinalStateAreRejected(AppointmentStatus from, AppointmentStatus to)
    {
        var appointment = Scheduled();

        MoveTo(appointment, from);

        Assert.Throws<InvalidOperationException>(() => MoveTo(appointment, to));
    }

    private static void MoveTo(Appointment appointment, AppointmentStatus status)
    {
        switch (status)
        {
            case AppointmentStatus.Confirmed: appointment.Confirm(); break;
            case AppointmentStatus.Completed: appointment.Complete(); break;
            case AppointmentStatus.Absent: appointment.MarkAbsent(); break;
            case AppointmentStatus.Canceled: appointment.Cancel(); break;
            default: throw new ArgumentOutOfRangeException(nameof(status));
        }
    }
}
