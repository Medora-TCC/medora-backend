using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Appointments.TeleConsentment;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Medora.Api.Tests.Controllers;

public class TelemedicineConsentControllerTests : IntegrationTestBase
{
    private Guid _patientUserId;
    private Guid _otherPatientUserId;
    private Guid _doctorUserId;

    private long _scheduledAppointmentId;
    private long _canceledAppointmentId;
    private long _termId;

    private static string ConsentUrl(long appointmentId) =>
        $"api/appointments/{appointmentId}/telemedicine-consent";

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        var term = new ConsentTerm();
        term.SetConsentTerm(
            title: "Termo de Telemedicina",
            content: "Texto do termo.",
            version: "1.0",
            type: ConsentTermType.Telemedicine);
        db.ConsentTerms.Add(term);

        var doctor = new DoctorFaker(doctorRole).Generate();
        var patient = new PatientFaker(patientRole).Generate();
        var otherPatient = new PatientFaker(patientRole).Generate();

        db.Doctors.Add(doctor);
        db.Patients.AddRange(patient, otherPatient);
        await db.SaveChangesAsync();

        var scheduled = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Scheduled).Generate();
        var canceled = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Canceled).Generate();

        db.Appointments.AddRange(scheduled, canceled);
        await db.SaveChangesAsync();

        db.TeleAppointments.AddRange(
            new TeleAppointmentFaker(scheduled).Generate(),
            new TeleAppointmentFaker(canceled).Generate());
        await db.SaveChangesAsync();

        _patientUserId = patient.Person.UserId;
        _otherPatientUserId = otherPatient.Person.UserId;
        _doctorUserId = doctor.Person.UserId;
        _scheduledAppointmentId = scheduled.Id;
        _canceledAppointmentId = canceled.Id;
        _termId = term.Id;
    }


    private void AuthenticateAs(Guid userId, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwtService.GenerateAccessToken(userId.ToString(), role);

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<T> QueryDb<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await query(db);
    }

    private Task<TeleAppointment> GetTeleFromDb(long appointmentId) =>
        QueryDb(db => db.TeleAppointments.AsNoTracking().FirstAsync(t => t.AppointmentId == appointmentId));

    private Task<HttpResponseMessage> Accept(long appointmentId) =>
        Client.PostAsync(ConsentUrl(appointmentId), null);


    [Fact]
    public async Task GetConsent_AsPatientNotAccepted_ReturnsTermAndCanAccept()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync(ConsentUrl(_scheduledAppointmentId));
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Status: {response.StatusCode} | Body: {content}");

        var body = await response.Content.ReadFromJsonAsync<TelemedicineConsentStatusOutput>();
        Assert.NotNull(body);
        Assert.False(body.Accepted);
        Assert.True(body.CanAccept);
        Assert.NotNull(body.Term);
        Assert.Equal(_termId, body.Term.Id);
    }

    [Fact]
    public async Task GetConsent_AsDoctorOfAppointment_ReturnsStatusButCannotAccept()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var body = await Client.GetFromJsonAsync<TelemedicineConsentStatusOutput>(ConsentUrl(_scheduledAppointmentId));

        Assert.NotNull(body);
        Assert.False(body.Accepted);
        Assert.False(body.CanAccept);
        Assert.Null(body.Term);
    }

    [Fact]
    public async Task GetConsent_AsAnotherPatient_ReturnsNotFound()
    {
        AuthenticateAs(_otherPatientUserId, "PATIENT");

        var response = await Client.GetAsync(ConsentUrl(_scheduledAppointmentId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetConsent_ForCanceledAppointment_CannotAccept()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var body = await Client.GetFromJsonAsync<TelemedicineConsentStatusOutput>(ConsentUrl(_canceledAppointmentId));

        Assert.NotNull(body);
        Assert.False(body.Accepted);
        Assert.False(body.CanAccept);
    }

    [Fact]
    public async Task GetConsent_WithoutToken_ReturnsUnauthorized()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.GetAsync(ConsentUrl(_scheduledAppointmentId));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task AcceptConsent_AsPatient_SavesConsentLinkedToAppointment()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Accept(_scheduledAppointmentId);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, $"Status: {response.StatusCode} | Body: {content}");

        var tele = await GetTeleFromDb(_scheduledAppointmentId);
        Assert.NotNull(tele.PatientConsentId);

        var consent = await QueryDb(db => db.UserConsents.AsNoTracking().FirstAsync(c => c.Id == tele.PatientConsentId));
        Assert.Equal(_patientUserId, consent.UserId);
        Assert.Equal(_termId, consent.TermId);
    }

    [Fact]
    public async Task AcceptConsent_ThenGet_ReturnsAccepted()
    {
        AuthenticateAs(_patientUserId, "PATIENT");
        await Accept(_scheduledAppointmentId);

        var body = await Client.GetFromJsonAsync<TelemedicineConsentStatusOutput>(ConsentUrl(_scheduledAppointmentId));

        Assert.NotNull(body);
        Assert.True(body.Accepted);
        Assert.False(body.CanAccept);
        Assert.NotNull(body.AcceptedAt);
        Assert.Null(body.Term);
    }

    [Fact]
    public async Task AcceptConsent_Twice_FailsAndKeepsSingleConsent()
    {
        AuthenticateAs(_patientUserId, "PATIENT");
        await Accept(_scheduledAppointmentId);

        var second = await Accept(_scheduledAppointmentId);

        Assert.False(second.IsSuccessStatusCode);
        var consents = await QueryDb(db => db.UserConsents.CountAsync(c => c.UserId == _patientUserId));
        Assert.Equal(1, consents);
    }

    [Fact]
    public async Task AcceptConsent_AsAnotherPatient_ReturnsNotFoundAndSavesNothing()
    {
        AuthenticateAs(_otherPatientUserId, "PATIENT");

        var response = await Accept(_scheduledAppointmentId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var tele = await GetTeleFromDb(_scheduledAppointmentId);
        Assert.Null(tele.PatientConsentId);
    }

    [Fact]
    public async Task AcceptConsent_ForCanceledAppointment_ReturnsBadRequest()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Accept(_canceledAppointmentId);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var tele = await GetTeleFromDb(_canceledAppointmentId);
        Assert.Null(tele.PatientConsentId);
    }

    [Fact]
    public async Task AcceptConsent_WithoutCurrentTerm_ReturnsNotFound()
    {
        // invalida o termo vigente
        await QueryDb(async db =>
        {
            var term = await db.ConsentTerms.FirstAsync(t => t.Id == _termId);
            term.InvalidateTerm();
            return await db.SaveChangesAsync();
        });

        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Accept(_scheduledAppointmentId);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var tele = await GetTeleFromDb(_scheduledAppointmentId);
        Assert.Null(tele.PatientConsentId);
    }

    [Fact]
    public async Task AcceptConsent_AsDoctor_ReturnsForbidden()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await Accept(_scheduledAppointmentId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}