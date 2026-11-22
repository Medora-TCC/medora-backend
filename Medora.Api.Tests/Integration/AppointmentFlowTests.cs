using FluentValidation;
using Medora.Application.ApplicationServices;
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Medora.Api.Tests.Integration;

[Trait("Category", "Integration")]
public class AppointmentFlowTests : IntegrationTestBase
{
    private const string TimeZoneId = ScheduleScenario.TimeZoneId;

    private static readonly DateOnly NextTuesday = NextWeekday(DayOfWeek.Tuesday);

    private readonly List<SendEmailMessage> _published = [];
    private readonly List<string> _invalidatedKeys = [];
    private readonly RecordingRedis _redis;

    private Guid _doctorId;
    private Guid _patientId;
    private Guid _patientUserId;
    private Guid _doctorUserId;
    private string _doctorEmail = null!;
    private string _patientEmail = null!;
    private string _connectionString = null!;

    public AppointmentFlowTests() => _redis = new RecordingRedis(_invalidatedKeys);

    protected override async Task SeedAsync(AppDbContext db)
    {
        var (doctor, patient) = await ScheduleScenario.SeedAsync(db);

        _doctorId = doctor.Id;
        _doctorUserId = doctor.Person.UserId;
        _doctorEmail = doctor.Person.User.Email;
        _patientId = patient.Id;
        _patientUserId = patient.Person.UserId;
        _patientEmail = patient.Person.User.Email;
        // GetConnectionString() do DbContext vem sem a senha
        _connectionString = Factory.Services.GetRequiredService<IConfiguration>().GetConnectionString("PostgresMasterConnection")!;
    }

    private static DateOnly NextWeekday(DayOfWeek weekday)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow.Date).AddDays(7);

        while (date.DayOfWeek != weekday)
            date = date.AddDays(1);

        return date;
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

    private ISqlConnectionFactory Sql => new PgSqlConnectionFactory(_connectionString);

    private DoctorAvailabilityCache Cache =>
        new(_redis, TimeProvider.System, new DoctorAvailabilityCacheOptions());

    private ScheduleAppointmentUseCase Scheduling(AppDbContext context) =>
        new(new ScheduleAppointmentInputValidator(),
            new CurrentPatientHelper(new PatientQueries(Sql)),
            new DoctorAvailabilityReader(new DoctorScheduleQueries(Sql), new DoctorQueries(Sql), Cache),
            new AppointmentQueries(Sql),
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
            new AppointmentAccessHelper(new PatientQueries(Sql), new DoctorQueries(Sql), new AppointmentRepository(context)),
            new AppointmentQueries(Sql),
            new RecordingMessageBus(_published),
            new UnitOfWork(context),
            Cache,
            new SettlePaymentOnCancellationUseCase(new FakePaymentGateway("success"), new AppointmentRepository(context)),
            new EmailDispatcherService(_redis, new RecordingMessageBus(_published), new AppointmentQueries(Sql)));

    private GetPatientAppointmentsUseCase Listing() =>
        new(new GetPatientAppointmentsInputValidator(),
            new CurrentPatientHelper(new PatientQueries(Sql)),
            new AppointmentQueries(Sql));

    private ScheduleAppointmentInput Booking(TimeOnly slotTime, AvailabilityType type = AvailabilityType.InPerson) =>
        new(_patientUserId, _doctorId, NextTuesday, slotTime, type);

    private static ChangeAppointmentStatusInput Change(Guid userId, long appointmentId, AppointmentStatusChange change) =>
        new(userId, appointmentId, change);

    private async Task<long> GivenAppointment(double hoursFromNow, AppointmentStatus status = AppointmentStatus.Scheduled)
    {
        await using var context = NewContext();

        var safeStart = DateTimeOffset.UtcNow.AddHours(Math.Abs(hoursFromNow));
        var appointment = Appointment.Schedule(_patientId, _doctorId, safeStart, safeStart.AddMinutes(30), AvailabilityType.InPerson, TimeZoneId);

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
        Assert.Equal(_patientId, saved.PatientId);
        Assert.Equal(TimeZoneId, saved.TimeZoneId);

        Assert.Equal([DoctorAvailabilityCache.Key(_doctorId, NextTuesday)], _invalidatedKeys);

        Assert.Equal(2, _published.Count);
        Assert.All(_published, message => Assert.Equal("AppointmentScheduled", message.TemplateName));
        Assert.Contains(_published, message => message.To == _patientEmail);
        Assert.Contains(_published, message => message.To == _doctorEmail);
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
        await using (var setup = NewContext())
        {
            var doctor = await setup.Doctors.SingleAsync(d => d.Id == _doctorId);
            var online = ScheduleScenario.NewSchedule(doctor);
            online.SetSpecificAvailability(NextTuesday, new TimeOnly(14, 0), new TimeOnly(15, 0), 30, AvailabilityType.Online, TimeZoneId);
            setup.DoctorSchedules.Add(online);
            await setup.SaveChangesAsync();
        }

        await using var context = NewContext();
        var output = await Scheduling(context).ScheduleAppointment(Booking(new TimeOnly(14, 0), AvailabilityType.Online));

        await using var check = NewContext();
        var room = await check.TeleAppointments.SingleAsync(t => t.AppointmentId == output.AppointmentId);

        Assert.Equal(12, room.MeetingCode.Length);
        Assert.Equal(TeleAppointment.DefaultPlatform, room.Platform);
        Assert.False(room.HasPatientConsent);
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
        var queries = new DoctorScheduleQueries(Sql);

        async Task<bool> IsFree() =>
            (await queries.GetDoctorAvailableSlots(_doctorId, NextTuesday, NextTuesday))
            .Any(slot => slot.SlotTime == slotTime);

        await using var context = NewContext();
        var output = await Scheduling(context).ScheduleAppointment(Booking(slotTime));

        Assert.False(await IsFree());

        await using var cancelContext = NewContext();
        await Transitions(cancelContext).ChangeAppointmentStatus(
            Change(_patientUserId, output.AppointmentId, AppointmentStatusChange.Canceled));

        Assert.True(await IsFree());
    }

    [Fact]
    public async Task Cancel_ByPatient_InvalidatesLocalDayAndNotifiesBothSides()
    {
        var appointmentId = await GivenAppointment(48);

        await using var context = NewContext();
        await Transitions(context).ChangeAppointmentStatus(Change(_patientUserId, appointmentId, AppointmentStatusChange.Canceled));

        Assert.Equal(AppointmentStatus.Canceled, await StatusOf(appointmentId));

        await using var verification = NewContext();
        var saved = await verification.Appointments.SingleAsync(a => a.Id == appointmentId);
        var localDate = ScheduleTime.LocalDate(saved.StartDateTime, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId));
        Assert.Equal([DoctorAvailabilityCache.Key(_doctorId, localDate)], _invalidatedKeys);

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
                Change(asPatient ? _patientUserId : _doctorUserId, appointmentId, AppointmentStatusChange.Canceled)));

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
                Change(patientOnly ? _doctorUserId : _patientUserId, appointmentId, change)));

        await using var rightSide = NewContext();
        await Transitions(rightSide).ChangeAppointmentStatus(
            Change(patientOnly ? _patientUserId : _doctorUserId, appointmentId, change));

        Assert.Equal(expected, await StatusOf(appointmentId));

        // só a confirmação avisa alguém, e só o paciente (quem confirmou foi o médico)
        if (change is AppointmentStatusChange.Confirmed)
        {
            var email = Assert.Single(_published);
            Assert.Equal("AppointmentConfirmed", email.TemplateName);
            Assert.Equal(_patientEmail, email.To);
        }
        else
        {
            Assert.Empty(_published);
        }
    }

    [Fact]
    public async Task List_RendersStartInTheDoctorsTimeZone()
    {
        await GivenAppointment(24);

        var output = await Listing().GetPatientAppointments(new GetPatientAppointmentsInput(_patientUserId, AppointmentListFilter.Upcoming));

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
        public Task PublishAsync<T>(string queueName, T message, CancellationToken ct = default)
        {
            if (message is SendEmailMessage email)
                published.Add(email);

            return Task.CompletedTask;
        }

        public Task PublishBatchAsync<T>(string queueName, IEnumerable<T> messages, CancellationToken ct = default)
        {
            throw new NotImplementedException();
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
