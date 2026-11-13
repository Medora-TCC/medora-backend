using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Domain.Constants;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Audit;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Medora.Api.Tests.Integration;

public class AuditTrailTests : IntegrationTestBase
{
    private Guid _doctorUserId;
    private Guid _doctorId;
    private Guid _patientUserId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        var doctor = new DoctorFaker(doctorRole).Generate();
        var patient = new PatientFaker(patientRole).Generate();

        db.Doctors.Add(doctor);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        _doctorUserId = doctor.Person.UserId;
        _doctorId = doctor.Id;
        _patientUserId = patient.Person.UserId;
    }

    private void AuthenticateAs(Guid userId, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var jwt = scope.ServiceProvider.GetRequiredService<IJwtService>();
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jwt.GenerateAccessToken(userId.ToString(), role));
    }

    private void Anonymous() => Client.DefaultRequestHeaders.Authorization = null;

    /// <summary>
    /// A auditoria é gravada em segundo plano: pergunta ao banco até o registro aparecer (ou estourar o tempo).
    /// </summary>
    private async Task<AuditEntry> WaitForEntry(Func<IQueryable<AuditEntry>, IQueryable<AuditEntry>> filter)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (DateTime.UtcNow < deadline)
        {
            using var scope = Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var entry = await filter(db.AuditEntries.AsNoTracking())
                .OrderByDescending(a => a.Id)
                .FirstOrDefaultAsync();

            if (entry is not null)
                return entry;

            await Task.Delay(100);
        }

        throw new TimeoutException("O registro de auditoria esperado não foi gravado em 5 segundos.");
    }

    [Fact]
    public async Task SuccessfulRequest_IsRecordedWithUserProcessAndStatus()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await Client.GetAsync("api/v1/Doctor/me/personal-data");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var entry = await WaitForEntry(q => q.Where(a =>
            a.UserId == _doctorUserId && a.Process == AuditProcesses.ViewPersonalData));

        Assert.Equal("DOCTOR", entry.Role);
        Assert.Equal("GET", entry.HttpMethod);
        Assert.Equal("api/v1/Doctor/me/personal-data", entry.Endpoint);
        Assert.Equal(200, entry.StatusCode);
        Assert.Equal(AuditResult.Success, entry.Result);
        Assert.NotNull(entry.DurationMs);
    }

    [Fact]
    public async Task RequestWithoutToken_IsRecordedAsDeniedWithoutUser()
    {
        Anonymous();

        var response = await Client.GetAsync("api/v1/Doctor/me/personal-data");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var entry = await WaitForEntry(q => q.Where(a =>
            a.Endpoint == "api/v1/Doctor/me/personal-data" && a.StatusCode == 401));

        Assert.Equal(AuditResult.Denied, entry.Result);
        Assert.Null(entry.UserId);
    }

    [Fact]
    public async Task PatientCallingDoctorEndpoint_IsRecordedAsDeniedWithUser()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync("api/v1/Doctor/me/personal-data");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var entry = await WaitForEntry(q => q.Where(a =>
            a.UserId == _patientUserId && a.StatusCode == 403));

        Assert.Equal(AuditResult.Denied, entry.Result);
        Assert.Equal("PATIENT", entry.Role);
    }

    [Fact]
    public async Task ValidationError_IsRecordedAsFailureWithExceptionAndErrorCode()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        var futureMonth = DateTime.UtcNow.AddYears(1).ToString("yyyy-MM");

        var response = await Client.PostAsJsonAsync("api/v1/Doctor/me/educations", new
        {
            type = "Graduation",
            institution = "Universidade Teste",
            course = "Medicina",
            startDate = futureMonth,
            endDate = (string?)null,
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var entry = await WaitForEntry(q => q.Where(a =>
            a.UserId == _doctorUserId && a.StatusCode == 400));

        Assert.Equal(AuditResult.Failure, entry.Result);
        Assert.Equal(nameof(ArgumentException), entry.ExceptionType);
        Assert.Equal("argument_error", entry.ErrorCode);
    }

    [Fact]
    public async Task RouteWithId_IsRecordedAsTemplate_NotRealValue()
    {
        Anonymous();

        await Client.GetAsync($"api/v1/Doctor/{_doctorId}");

        var entry = await WaitForEntry(q => q.Where(a =>
            a.HttpMethod == "GET" && a.Endpoint!.StartsWith("api/v1/Doctor/{")));

        Assert.Equal("api/v1/Doctor/{id:guid}", entry.Endpoint);
        Assert.DoesNotContain(_doctorId.ToString(), entry.Endpoint);
    }

    [Fact]
    public async Task ChangingPersonalData_RecordsFieldName_ButNotPersonalValue()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        const string newPhone = "41988887777";

        var response = await Client.PatchAsJsonAsync("api/v1/Doctor/me/personal-data/contact", new
        {
            phone = newPhone,
            phone2 = (string?)null,
            socialName = (string?)null,
            gender = (string?)null,
            race = "None",
            timeZoneId = (string?)null,
        });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var entry = await WaitForEntry(q => q.Where(a =>
            a.Process == AuditProcesses.DataChange && a.ResourceType == "Person" && a.UserId == _doctorUserId));

        Assert.NotNull(entry.MetadataJson);

        using var json = JsonDocument.Parse(entry.MetadataJson);
        var phoneChange = json.RootElement
            .GetProperty("changes")
            .EnumerateArray()
            .Single(change => change.GetProperty("field").GetString() == "Phone");

        Assert.False(phoneChange.TryGetProperty("old", out _));
        Assert.False(phoneChange.TryGetProperty("new", out _));

        Assert.DoesNotContain(newPhone, entry.MetadataJson);
    }

    [Fact]
    public async Task Database_RejectsUpdateAndDelete_OnAuditEntries()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        await Client.GetAsync("api/v1/Doctor/me/personal-data");
        var entry = await WaitForEntry(q => q.Where(a => a.UserId == _doctorUserId));

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var updateError = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE ""AuditEntries"" SET ""Process"" = 'Alterado' WHERE ""Id"" = {entry.Id}"));
        Assert.Contains("somente inserção", updateError.MessageText);

        var deleteError = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlInterpolatedAsync($@"DELETE FROM ""AuditEntries"" WHERE ""Id"" = {entry.Id}"));
        Assert.Contains("somente inserção", deleteError.MessageText);
    }

    [Fact]
    public async Task RetentionPurge_RemovesExpired_KeepsValid_AndRecordsItself()
    {
        var marker = $"teste-retencao-{Guid.NewGuid():N}";
        var now = DateTime.UtcNow;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditEntries.AddRange(
                new AuditEntry { OccurredAtUtc = now.AddYears(-2), Endpoint = $"{marker}-geral-vencido", Result = AuditResult.Success },
                new AuditEntry { OccurredAtUtc = now.AddYears(-3), Process = AuditProcesses.Login, Endpoint = $"{marker}-login-vencido", Result = AuditResult.Success },
                new AuditEntry { OccurredAtUtc = now.AddYears(-3), Process = AuditProcesses.ViewMedicalRecord, Endpoint = $"{marker}-prontuario", Result = AuditResult.Success },
                new AuditEntry { OccurredAtUtc = now.AddMonths(-6), Endpoint = $"{marker}-geral-recente", Result = AuditResult.Success });
            await db.SaveChangesAsync();
        }

        var worker = Factory.Services.GetServices<IHostedService>().OfType<AuditRetentionWorker>().Single();
        await worker.PurgeAsync(CancellationToken.None);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var remaining = await db.AuditEntries.AsNoTracking()
                .Where(a => a.Endpoint!.StartsWith(marker))
                .Select(a => a.Endpoint)
                .ToListAsync();

            Assert.Equal(2, remaining.Count);
            Assert.Contains($"{marker}-prontuario", remaining);
            Assert.Contains($"{marker}-geral-recente", remaining);

            Assert.True(await db.AuditEntries.AnyAsync(a => a.Process == AuditProcesses.AuditRetentionPurge));
        }
    }
}