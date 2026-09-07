using Medora.Application.Caching;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.Dapper.Queries;

namespace Medora.Api.Tests.Integration;

[Trait("Category", "Integration")]
[Collection(SeedDevDatabaseCollection.Name)]
public class DoctorScheduleQueriesTests
{
    private const string ConnectionString = "Host=localhost;Port=10007;Database=medora;Username=admin;Password=admin_pwd;Pooling=false";

    private static readonly Guid DoctorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid UserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateOnly Tuesday = new(2026, 8, 18);

    private static ISqlConnectionFactory Factory => new PgSqlConnectionFactory(ConnectionString);

    [Fact]
    public async Task GetDoctorDailySchedule_ResolvesRecurringPointAndBlockedRules()
    {
        var queries = new DoctorScheduleQueries(Factory);

        var slots = await queries.GetDoctorDailySchedule(DoctorId, Tuesday);

        var times = slots.Select(s => s.SlotTime.ToString("HH:mm")).ToList();

        Assert.Equal(["08:00", "08:30", "09:00", "09:30", "10:00", "10:30", "11:30", "12:00", "12:30", "13:00", "13:30"], times);

        Assert.Equal(AvailabilityType.InPerson, slots.Single(s => s.SlotTime == new TimeOnly(9, 0)).Type);
        Assert.Equal(AvailabilityType.Online, slots.Single(s => s.SlotTime == new TimeOnly(10, 0)).Type);

        Assert.All(slots, slot =>
        {
            Assert.Equal(AppointmentStatus.Available, slot.Status);
            Assert.Null(slot.PatientId);
            Assert.Null(slot.AppointmentId);
        });
    }

    [Fact]
    public async Task GetDoctorDailySchedule_ConvertsLocalTimeToUtc()
    {
        var queries = new DoctorScheduleQueries(Factory);

        var slots = await queries.GetDoctorDailySchedule(DoctorId, Tuesday);

        var first = slots[0];
        Assert.Equal(new TimeOnly(8, 0), first.SlotTime);
        Assert.Equal(new DateTime(2026, 8, 18, 11, 0, 0, DateTimeKind.Utc), first.StartDateTime.ToUniversalTime());
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_FiltersByType()
    {
        var queries = new DoctorScheduleQueries(Factory);

        var all = await queries.GetDoctorAvailableSlots(DoctorId, Tuesday, Tuesday);

        var online = all.Where(slot => DoctorAvailabilityReader.Matches(slot, AvailabilityType.Online)).ToList();

        Assert.NotEmpty(online);
        Assert.All(online, slot => Assert.Equal(AvailabilityType.Online, slot.Type));
        Assert.DoesNotContain(online, slot => slot.SlotTime == new TimeOnly(11, 0)); // bloqueado
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_WithoutFilter_MatchesDailySchedule()
    {
        var queries = new DoctorScheduleQueries(Factory);

        var all = await queries.GetDoctorAvailableSlots(DoctorId, Tuesday, Tuesday);
        var daily = await queries.GetDoctorDailySchedule(DoctorId, Tuesday);

        // Nenhuma consulta marcada no seed, então livres == agenda inteira
        Assert.Equal(daily.Select(s => s.SlotTime), all.Select(s => s.SlotTime));
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_OverARange_GroupsSlotsByTheirOwnDay()
    {
        var queries = new DoctorScheduleQueries(Factory);

        var nextTuesday = Tuesday.AddDays(7);

        var range = await queries.GetDoctorAvailableSlots(DoctorId, Tuesday, nextTuesday);
        var singleDay = await queries.GetDoctorAvailableSlots(DoctorId, Tuesday, Tuesday);

        Assert.All(range, slot => Assert.InRange(slot.Date, Tuesday, nextTuesday));

        Assert.Equal(
            singleDay.Select(slot => slot.SlotTime),
            range.Where(slot => slot.Date == Tuesday).Select(slot => slot.SlotTime));

        Assert.DoesNotContain(range, slot => slot.Date == Tuesday && slot.SlotTime == new TimeOnly(11, 0));
        Assert.Contains(range, slot => slot.Date == nextTuesday && slot.SlotTime == new TimeOnly(11, 0));
    }

    [Fact]
    public async Task GetDoctorIdByUserId_ResolvesDoctorFromUser()
    {
        var queries = new DoctorQueries(Factory);

        var doctorId = await queries.GetDoctorIdByUserId(UserId);

        Assert.Equal(DoctorId, doctorId);
    }

    [Fact]
    public async Task GetDoctorIdByUserId_ReturnsNullForNonDoctor()
    {
        var queries = new DoctorQueries(Factory);

        var doctorId = await queries.GetDoctorIdByUserId(Guid.NewGuid());

        Assert.Null(doctorId);
    }
}
