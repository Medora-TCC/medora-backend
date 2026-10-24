using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.MedicalRecords;
using Medora.Application.UseCases.MedicalRecords.GetByAppointment;
using Medora.Domain.Enums;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Api.Tests.Controllers;

public class MedicalRecordControllerTests : IntegrationTestBase
{
    private const string Content = """{"root":{"type":"root","children":[{"type":"paragraph","children":[{"type":"text","text":"Paciente relata diarréia.","format":0}]}]}}""";

    private const string OtherContent = """{"root":{"type":"root","children":[{"type":"paragraph","children":[{"type":"text","text":"Retorno em 15 dias.","format":0}]}]}}""";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Guid _doctorUserId;
    private Guid _otherDoctorUserId;
    private Guid _patientUserId;
    private long _confirmedAppointmentId;
    private long _scheduledAppointmentId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        var doctor = new DoctorFaker(doctorRole).Generate();
        var otherDoctor = new DoctorFaker(doctorRole).Generate();
        var patient = new PatientFaker(patientRole).Generate();

        var confirmed = new AppointmentFaker(doctor, patient, AvailabilityType.InPerson, AppointmentStatus.Confirmed).Generate();
        var scheduled = new AppointmentFaker(doctor, patient, AvailabilityType.InPerson).Generate();

        db.Doctors.AddRange(doctor, otherDoctor);
        db.Patients.Add(patient);
        db.Appointments.AddRange(confirmed, scheduled);
        await db.SaveChangesAsync();

        _doctorUserId = doctor.Person.UserId;
        _otherDoctorUserId = otherDoctor.Person.UserId;
        _patientUserId = patient.Person.UserId;
        _confirmedAppointmentId = confirmed.Id;
        _scheduledAppointmentId = scheduled.Id;
    }

    private void AuthenticateAs(Guid userId, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwtService.GenerateAccessToken(userId.ToString(), role);

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static string DraftUrl(long appointmentId) => $"api/appointments/{appointmentId}/medical-record";

    private Task<HttpResponseMessage> SaveDraft(long appointmentId, string contentJson) => Client.PutAsJsonAsync(DraftUrl(appointmentId), new { contentJson });

    [Fact]
    public async Task Get_BeforeAnySave_ReturnsNoRecordAndWritable()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var body = await Client.GetFromJsonAsync<AppointmentMedicalRecordOutput>(DraftUrl(_confirmedAppointmentId), Json);

        Assert.NotNull(body);
        Assert.Null(body.Record);
        Assert.True(body.IsWritable);
    }

    [Fact]
    public async Task Get_OnAppointmentNotConfirmed_IsNotWritable()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var body = await Client.GetFromJsonAsync<AppointmentMedicalRecordOutput>(DraftUrl(_scheduledAppointmentId), Json);

        Assert.NotNull(body);
        Assert.False(body.IsWritable);
        Assert.Equal(AppointmentStatus.Scheduled, body.AppointmentStatus);
    }

    [Fact]
    public async Task SaveDraft_TwiceOnSameAppointment_UpdatesTheSameRecord()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var first = await SaveDraft(_confirmedAppointmentId, Content);
        Assert.True(first.StatusCode == HttpStatusCode.OK, await first.Content.ReadAsStringAsync());
        var created = await first.Content.ReadFromJsonAsync<MedicalRecordOutput>(Json);

        var second = await SaveDraft(_confirmedAppointmentId, OtherContent);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var current = (await Client.GetFromJsonAsync<AppointmentMedicalRecordOutput>(DraftUrl(_confirmedAppointmentId), Json))?.Record;

        Assert.NotNull(created);
        Assert.NotNull(current);
        Assert.Equal(created.Id, current.Id);
        Assert.Contains("Retorno em 15 dias.", current.ContentJson);
        Assert.False(current.IsFinalized);
    }

    [Fact]
    public async Task SaveDraft_WithContentOutsideEditorFormat_ReturnsBadRequest()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await SaveDraft(_confirmedAppointmentId, "<p>texto em HTML</p>");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SaveDraft_OnAppointmentNotConfirmed_ReturnsConflict()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await SaveDraft(_scheduledAppointmentId, Content);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SaveDraft_ByAnotherDoctor_ReturnsNotFound()
    {
        AuthenticateAs(_otherDoctorUserId, "DOCTOR");

        var response = await SaveDraft(_confirmedAppointmentId, Content);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SaveDraft_ByPatient_IsForbidden()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await SaveDraft(_confirmedAppointmentId, Content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SaveDraft_AfterFinalized_ReturnsConflict()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        await SaveDraft(_confirmedAppointmentId, Content);

        using (var scope = CreateScope())
        {
            var db = CreateDbContext(scope);
            var record = await db.MedicalRecords.SingleAsync(mr => mr.AppointmentId == _confirmedAppointmentId);
            record.FinalizeRecord();
            await db.SaveChangesAsync();
        }

        var response = await SaveDraft(_confirmedAppointmentId, OtherContent);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Finalize_ByAnotherDoctor_ReturnsNotFound()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        var saved = await (await SaveDraft(_confirmedAppointmentId, Content)).Content.ReadFromJsonAsync<MedicalRecordOutput>(Json);

        AuthenticateAs(_otherDoctorUserId, "DOCTOR");
        var response = await Client.PostAsync($"api/medical-records/{saved!.Id}/finalize", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetPdf_BeforeFinalizing_ReturnsNotFound()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        var saved = await (await SaveDraft(_confirmedAppointmentId, Content)).Content.ReadFromJsonAsync<MedicalRecordOutput>(Json);

        var response = await Client.GetAsync($"api/medical-records/{saved!.Id}/pdf");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
