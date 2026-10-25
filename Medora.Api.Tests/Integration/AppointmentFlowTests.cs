using FluentValidation;
using Medora.Application.Caching;
using Medora.Application.Exceptions;
using Medora.Application.Helpers;
using Medora.Application.Interfaces.Data;
using Medora.Application.Interfaces.Data.Dapper;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Messages;
using Medora.Application.UseCases.Appointments.ChangeAppointmentStatus;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.Appointments.ScheduleAppointment;
using Medora.Application.UseCases.Payments;
using Medora.Infrastructure.ExternalApis.Payments;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.Dapper;
using Medora.Infrastructure.Data.Dapper.Queries;
using Medora.Infrastructure.Data.EF;
using Medora.Infrastructure.Data.EF.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Medora.Api.Tests.Integration;

[Trait("Category", "Integration")]
[Collection(SeedDevDatabaseCollection.Name)]
public class AppointmentFlowTests : IAsyncLifetime
{
    private const string TimeZoneId = "America/Sao_Paulo";

    private static readonly Guid DoctorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PatientId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid PatientUserId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid DoctorUserId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly DateOnly NextTuesday = NextWeekday(DayOfWeek.Tuesday);

    private readonly List<SendEmailMessage> _published = [];
    private readonly List<string> _invalidatedKeys = [];
    private readonly RecordingRedis _redis;

    private readonly string _connectionString;

    public AppointmentFlowTests(SeedDevDatabaseFixture database)
    {
        _redis = new RecordingRedis(_invalidatedKeys);
        _connectionString = database.ConnectionString;
    }

    public Task InitializeAsync() => CleanAppointments();

    public Task DisposeAsync() => CleanAppointments();

    private static DateOnly NextWeekday(DayOfWeek weekday)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow.Date).AddDays(7);

        while (date.DayOfWeek != weekday)
            date = date.AddDays(1);

        return date;
    }

    private async Task CleanAppointments()
    {
        await Execute("""DELETE FROM "TeleAppointments" WHERE "AppointmentId" IN (SELECT "Id" FROM "Appointments" WHERE "DoctorId" = @doctor)""", ("doctor", DoctorId));
        await Execute("""DELETE FROM "Appointments" WHERE "DoctorId" = @doctor""", ("doctor", DoctorId));
    }

    private async Task Execute(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);

        await command.ExecuteNonQueryAsync();
    }

    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connectionString, b => b.UseNetTopologySuite())
            .Options);

    private ISqlConnectionFactory Factory => new PgSqlConnectionFactory(_connectionString);

    private DoctorAvailabilityCache Cache =>
        new(_redis, TimeProvider.System, new DoctorAvailabilityCacheOptions());

    private ScheduleAppointmentUseCase Scheduling(AppDbContext context) =>
        new(new ScheduleAppointmentInputValidator(),
            new CurrentPatientHelper(new PatientQueries(Factory)),
            new DoctorAvailabilityReader(new DoctorScheduleQueries(Factory), Cache),
            new AppointmentQueries(Factory),
            new AppointmentRepository(context),
            new TeleAppointmentRepository(context),
            new RecordingMessageBus(_published),
            new UnitOfWork(context),
            Cache,
            new TeleconsultationPriceHelper(new AppointmentRepository(context), new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [TeleconsultationPriceHelper.DefaultPriceKey] = "150" })
                .Build()));

    private ChangeAppointmentStatusUseCase Transitions(AppDbContext context) =>
        new(new ChangeAppointmentStatusInputValidator(),
            new AppointmentAccessHelper(new PatientQueries(Factory), new DoctorQueries(Factory), new AppointmentRepository(context)),
            new AppointmentQueries(Factory),
            new RecordingMessageBus(_published),
            new UnitOfWork(context),
            Cache,
            new SettlePaymentOnCancellationUseCase(new FakePaymentGateway("success"), new AppointmentRepository(context)));

    private GetPatientAppointmentsUseCase Listing() =>
        new(new GetPatientAppointmentsInputValidator(),
            new CurrentPatientHelper(new PatientQueries(Factory)),
            new AppointmentQueries(Factory));

    private static ScheduleAppointmentInput Booking(TimeOnly slotTime, AvailabilityType type = AvailabilityType.InPerson) =>
        new(PatientUserId, DoctorId, NextTuesday, slotTime, type);

    private static ChangeAppointmentStatusInput Change(Guid userId, long appointmentId, AppointmentStatusChange change) =>
        new(userId, appointmentId, change);

    private async Task<long> GivenAppointment(double hoursFromNow, AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        await using var context = NewContext();

        var safeStart = DateTimeOffset.UtcNow.AddHours(Math.Abs(hoursFromNow));
        var appointment = Appointment.Schedule(PatientId, DoctorId, safeStart, safeStart.AddMinutes(30), AvailabilityType.InPerson, TimeZoneId);

        await context.Appointments.AddAsync(appointment);
        await context.SaveChangesAsync();

        var start = DateTimeOffset.UtcNow.AddHours(hoursFromNow);

        await Execute(
            """UPDATE "Appointments" SET "StartDateTime" = @start, "EndDateTime" = @end, "Status" = @status WHERE "Id" = @id""",
            ("start", start), ("end", start.AddMinutes(30)), ("status", status.ToString()), ("id", appointment.Id));

        return appointment.Id;
    }

    private async Task<AppointmentStatus> StatusOf(long appointmentId)
    {
        await using var context = NewContext();

        return (await context.Appointments.SingleAsync(a => a.Id == appointmentId)).Status;
    }

    [Fact]
    public async Task Schedules_PersistsInUtc_InvalidatesCache_AndNotifiesBothSides()
    {
        await using var context = NewContext();

        var output = await Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(8, 0)));

        Assert.Equal(AppointmentStatus.Scheduled, output.Status);
        Assert.Equal(new TimeSpan(11, 0, 0), output.StartDateTime.ToUniversalTime().TimeOfDay);
        Assert.Equal(new TimeSpan(11, 30, 0), output.EndDateTime.ToUniversalTime().TimeOfDay);

        await using var verification = NewContext();
        var saved = await verification.Appointments.SingleAsync(a => a.Id == output.AppointmentId);
        Assert.Equal(PatientId, saved.PatientId);
        Assert.Equal(TimeZoneId, saved.TimeZoneId);

        Assert.Equal([DoctorAvailabilityCache.Key(DoctorId, NextTuesday)], _invalidatedKeys);

        Assert.Equal(2, _published.Count);
        Assert.All(_published, message => Assert.Equal("AppointmentScheduled", message.TemplateName));
        Assert.Contains(_published, message => message.To == "paciente.teste@medora.dev");
        Assert.Contains(_published, message => message.To == "dra.teste@medora.dev");
    }

    [Fact]
    public async Task Schedules_RejectsModalityTheSlotDoesNotOffer()
    {
        await using var context = NewContext();

        var conflict = await Assert.ThrowsAsync<ConflictException>(() =>
            Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(8, 0), AvailabilityType.Online)));

        Assert.Contains("InPerson", conflict.Message);
    }

    [Fact]
    public async Task Schedules_OnlineAppointmentCreatesItsMeetingRoom()
    {
        await Execute(
            """
            INSERT INTO "DoctorSchedules"
              ("DoctorId","RuleType","Type","SpecificDate","StartTime","EndTime","SlotDurationMinutes","TimeZoneId","CreatedAt","UpdatedAt")
            VALUES (@doctor,'Available','Online',@date,'14:00','15:00',30,'America/Sao_Paulo',now(),now())
            """,
            ("doctor", DoctorId), ("date", NextTuesday));

        try
        {
            await using var context = NewContext();
            var output = await Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(14, 0), AvailabilityType.Online));

            await using var check = NewContext();
            var room = await check.TeleAppointments.SingleAsync(t => t.AppointmentId == output.AppointmentId);

            Assert.Equal(12, room.MeetingCode.Length);
            Assert.Equal(TeleAppointment.DefaultPlatform, room.Platform);
            Assert.False(room.HasPatientConsent);
        }
        finally
        {
            await Execute("""DELETE FROM "DoctorSchedules" WHERE "DoctorId" = @doctor AND "SpecificDate" = @date""",
                ("doctor", DoctorId), ("date", NextTuesday));
        }
    }

    [Fact]
    public async Task Schedules_RejectsSlotOutsideTheGrid()
    {
        await using var context = NewContext();

        await Assert.ThrowsAsync<ConflictException>(() =>
            Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(6, 0))));
    }

    [Fact]
    public async Task Schedules_RejectsSlotAlreadyTaken()
    {
        await using var context = NewContext();
        await Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(8, 30)));

        await using var second = NewContext();

        await Assert.ThrowsAsync<ConflictException>(() =>
            Scheduling(second).ScheduleAppointment(Booking(new TimeOnly(8, 30))));
    }

    [Fact]
    public async Task Schedules_ConcurrentBookingLosesAtTheUniqueIndex()
    {
        await using var first = NewContext();
        await using var second = NewContext();

        var firstUseCase = Scheduling(first);
        var secondUseCase = Scheduling(second);
        var input = Booking(new TimeOnly(9, 0));

        var results = await Task.WhenAll(
            Attempt(() => firstUseCase.ScheduleAppointment(input)),
            Attempt(() => secondUseCase.ScheduleAppointment(input)));

        Assert.Equal(1, results.Count(exception => exception is null));
        Assert.IsType<ConflictException>(Assert.Single(results.Where(exception => exception is not null)));
    }

    [Fact]
    public async Task CanceledAppointment_ReleasesTheSlotBackToAvailability()
    {
        var slotTime = new TimeOnly(10, 30);
        var queries = new DoctorScheduleQueries(Factory);

        async Task<bool> IsFree() =>
            (await queries.GetDoctorAvailableSlots(DoctorId, NextTuesday, NextTuesday))
            .Any(slot => slot.SlotTime == slotTime);

        await using var context = NewContext();
        var output = await Scheduling(context).ScheduleAppointment(Booking(slotTime));

        Assert.False(await IsFree());

        await using var cancelContext = NewContext();
        await Transitions(cancelContext).ChangeAppointmentStatus(
            Change(PatientUserId, output.AppointmentId, AppointmentStatusChange.Canceled));

        Assert.True(await IsFree());
    }

    [Fact]
    public async Task Cancel_ByPatient_InvalidatesLocalDayAndNotifiesBothSides()
    {
        var appointmentId = await GivenAppointment(48);

        await using var context = NewContext();
        await Transitions(context).ChangeAppointmentStatus(Change(PatientUserId, appointmentId, AppointmentStatusChange.Canceled));

        Assert.Equal(AppointmentStatus.Canceled, await StatusOf(appointmentId));

        await using var verification = NewContext();
        var saved = await verification.Appointments.SingleAsync(a => a.Id == appointmentId);
        var localDate = ScheduleTime.LocalDate(saved.StartDateTime, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId));
        Assert.Equal([DoctorAvailabilityCache.Key(DoctorId, localDate)], _invalidatedKeys);

        Assert.Equal(2, _published.Count);
        Assert.All(_published, message => Assert.Equal("AppointmentCanceled", message.TemplateName));
    }

    [Theory]
    [InlineData(5, true)] // paciente, na janela de 24h
    [InlineData(30, false)] // médico, na janela de 72h
    public async Task Cancel_RespectsEachSidesNoticeWindow(double hoursFromNow, bool asPatient)
    {
        var appointmentId = await GivenAppointment(hoursFromNow);

        await using var context = NewContext();

        var conflict = await Assert.ThrowsAsync<ConflictException>(() =>
            Transitions(context).ChangeAppointmentStatus(
                Change(asPatient ? PatientUserId : DoctorUserId, appointmentId, AppointmentStatusChange.Canceled)));

        Assert.Contains(asPatient ? "24" : "72", conflict.Message);
        Assert.Empty(_published);
    }

    [Theory]
    [InlineData(AppointmentStatusChange.Confirmed, AppointmentStatus.Confirmed, false)]
    [InlineData(AppointmentStatusChange.Completed, AppointmentStatus.Completed, false)]
    [InlineData(AppointmentStatusChange.Absent, AppointmentStatus.Absent, false)]
    public async Task Transition_IsRestrictedToItsSide( AppointmentStatusChange change, AppointmentStatus expected, bool patientOnly)
    {
        var appointmentId = await GivenAppointment(48);

        await using var wrongSide = NewContext();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            Transitions(wrongSide).ChangeAppointmentStatus(
                Change(patientOnly ? DoctorUserId : PatientUserId, appointmentId, change)));

        await using var rightSide = NewContext();
        await Transitions(rightSide).ChangeAppointmentStatus(
            Change(patientOnly ? PatientUserId : DoctorUserId, appointmentId, change));

        Assert.Equal(expected, await StatusOf(appointmentId));
    }

    [Fact]
    public async Task List_RendersStartInTheDoctorsTimeZone()
    {
        await GivenAppointment(24);

        var output = await Listing().GetPatientAppointments(new GetPatientAppointmentsInput(PatientUserId, AppointmentListFilter.Upcoming));

        var item = output.Items[0];
        var expected = ScheduleTime.FormatLocal(item.StartDateTime, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId));

        Assert.Equal(expected, item.LocalStartDateTime);
        Assert.NotEqual(item.StartDateTime.ToString("dd/MM/yyyy HH:mm"), item.LocalStartDateTime);
    }

    private static async Task<Exception?> Attempt(Func<Task> action)
    {
        try
        {
            await action();

            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    private sealed class RecordingMessageBus(List<SendEmailMessage> published) : IMessageBus
    {
        public Task PublishAsync<T>(string queueName, T message)
        {
            if (message is SendEmailMessage email)
                published.Add(email);

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingRedis(List<string> deletedKeys) : IRedisService
    {
        private readonly Dictionary<string, string> _values = [];

        public Task<bool> KeyDeleteAsync(string key)
        {
            deletedKeys.Add(key);

            return Task.FromResult(_values.Remove(key));
        }

        public Task<string?[]> GetManyAsync(IReadOnlyList<string> keys) =>
            Task.FromResult(keys.Select(key => _values.GetValueOrDefault(key)).ToArray());

        public Task SetManyAsync(IReadOnlyDictionary<string, string> values, TimeSpan? expiry = null)
        {
            foreach (var (key, value) in values)
                _values[key] = value;

            return Task.CompletedTask;
        }

        public Task<bool> SetAsync(string key, string value, TimeSpan? expiry = null, CacheCondition? condition = CacheCondition.NotExists) => Task.FromResult(true);
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task<bool> KeyExpireAsync(string key, TimeSpan expiry) => Task.FromResult(true);
        public Task RevokeAllAsync(string pattern) => Task.CompletedTask;
        public Task<long> KeyDeleteAsync(IReadOnlyList<string> keys) => Task.FromResult((long)keys.Count(_values.Remove));
    }
}
