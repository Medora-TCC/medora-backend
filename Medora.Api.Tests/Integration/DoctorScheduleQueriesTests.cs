using Medora.Application.Caching;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.Dapper.Queries;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Medora.Api.Tests.Integration;

[Trait("Category", "Integration")]
public class DoctorScheduleQueriesTests : IntegrationTestBase
{
    private static readonly DateOnly Tuesday = ScheduleScenario.Tuesday;

    private Guid _doctorId;
    private Guid _userId;
    private string _connectionString = null!;

    protected override async Task SeedAsync(AppDbContext db)
    {
        var (doctor, _) = await ScheduleScenario.SeedAsync(db);

        _doctorId = doctor.Id;
        _userId = doctor.Person.UserId;
        // GetConnectionString() do DbContext vem sem a senha
        _connectionString = Factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("PostgresMasterConnection")!;
    }

    private ISqlConnectionFactory Sql => new PgSqlConnectionFactory(_connectionString);

    [Fact]
    public async Task GetDoctorDailySchedule_ResolvesRecurringPointAndBlockedRules()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var slots = await queries.GetDoctorDailySchedule(_doctorId, Tuesday);

        var times = slots.Select(s => s.StartTime.ToString("HH:mm")).ToList();

        Assert.Equal(["08:00", "08:30", "09:00", "09:30", "10:00", "10:30", "11:00", "11:30", "12:00", "12:30", "13:00", "13:30"], times);

        Assert.Equal(AvailabilityType.InPerson, slots.Single(s => s.StartTime == new TimeOnly(9, 0)).Type);
        Assert.Equal(AvailabilityType.Online, slots.Single(s => s.StartTime == new TimeOnly(10, 0)).Type);
    }

    [Fact]
    public async Task GetDoctorDailySchedule_ShowsBlockedSlotWithItsBlockId()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var slots = await queries.GetDoctorDailySchedule(_doctorId, Tuesday);

        var blocked = slots.Single(s => s.StartTime == new TimeOnly(11, 0));

        Assert.Equal(SlotStatus.Blocked, blocked.Status);
        Assert.NotNull(blocked.BlockId);
    }

    [Fact]
    public async Task GetDoctorDailySchedule_OtherSlotsAreAvailableWithoutBlockId()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var slots = await queries.GetDoctorDailySchedule(_doctorId, Tuesday);

        Assert.All(slots.Where(s => s.StartTime != new TimeOnly(11, 0)), slot =>
        {
            Assert.Equal(SlotStatus.Available, slot.Status);
            Assert.Null(slot.BlockId);
        });
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_FiltersByType()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var all = await queries.GetDoctorAvailableSlots(_doctorId, Tuesday, Tuesday);

        var online = all.Where(slot => DoctorAvailabilityReader.Matches(slot, AvailabilityType.Online)).ToList();

        Assert.NotEmpty(online);
        Assert.All(online, slot => Assert.Equal(AvailabilityType.Online, slot.Type));
        Assert.DoesNotContain(online, slot => slot.SlotTime == new TimeOnly(11, 0)); // bloqueado
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_WithoutFilter_MatchesDailySchedule()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var all = await queries.GetDoctorAvailableSlots(_doctorId, Tuesday, Tuesday);
        var daily = await queries.GetDoctorDailySchedule(_doctorId, Tuesday);

        // Nenhuma consulta marcada no seed, então livres == horários Available da agenda
        Assert.Equal(
            daily.Where(s => s.Status == SlotStatus.Available).Select(s => s.StartTime),
            all.Select(s => s.SlotTime));
    }

    [Fact]
    public async Task GetDoctorAvailableSlots_OverARange_GroupsSlotsByTheirOwnDay()
    {
        var queries = new DoctorScheduleQueries(Sql);

        var nextTuesday = Tuesday.AddDays(7);

        var range = await queries.GetDoctorAvailableSlots(_doctorId, Tuesday, nextTuesday);
        var singleDay = await queries.GetDoctorAvailableSlots(_doctorId, Tuesday, Tuesday);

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
        var queries = new DoctorQueries(Sql);

        var doctorId = await queries.GetDoctorIdByUserId(_userId);

        Assert.Equal(_doctorId, doctorId);
    }

    [Fact]
    public async Task GetDoctorIdByUserId_ReturnsNullForNonDoctor()
    {
        var queries = new DoctorQueries(Sql);

        var doctorId = await queries.GetDoctorIdByUserId(Guid.NewGuid());

        Assert.Null(doctorId);
    }
}
