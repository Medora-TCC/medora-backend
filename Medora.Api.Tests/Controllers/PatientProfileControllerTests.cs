using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Patients.GetPayments;
using Medora.Application.UseCases.Patients.GetProfile;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Medora.Api.Tests.Controllers;

public class PatientProfileControllerTests : IntegrationTestBase
{
    private const string ProfileUrl = "api/Patient/me";
    private const string PaymentsUrl = "api/Patient/me/payments";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Guid _patientUserId;
    private Guid _otherPatientUserId;
    private Guid _doctorUserId;
    private string _patientName = null!;
    private string _patientEmail = null!;
    private string? _patientCpf;
    private string _doctorName = null!;

    private long _olderPaymentId;
    private long _newerPaymentId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctorRole = await db.Roles.FirstAsync(r => r.Name == "DOCTOR");
        var patientRole = await db.Roles.FirstAsync(r => r.Name == "PATIENT");

        var doctor = new DoctorFaker(doctorRole).Generate();
        var patient = new PatientFaker(patientRole).Generate();
        var otherPatient = new PatientFaker(patientRole).Generate();

        db.Doctors.Add(doctor);
        db.Patients.AddRange(patient, otherPatient);
        await db.SaveChangesAsync();

        var first = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Confirmed).Generate();
        var second = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Canceled).Generate();
        var ofOtherPatient = new AppointmentFaker(doctor, otherPatient, AvailabilityType.Online, AppointmentStatus.Confirmed).Generate();

        db.Appointments.AddRange(first, second, ofOtherPatient);
        await db.SaveChangesAsync();

        var older = Payment.CreateAuthorized(first.Id, 150m, "gw-older", "visa", "4242");
        older.Capture();
        db.Payments.Add(older);
        await db.SaveChangesAsync();

        var newer = Payment.CreateAuthorized(second.Id, 200m, "gw-newer", "master", "5555");
        newer.Refund(RefundReason.PatientCancellation);
        db.Payments.AddRange(newer, Payment.CreateAuthorized(ofOtherPatient.Id, 99m, "gw-other", "visa", "1111"));
        await db.SaveChangesAsync();

        _patientUserId = patient.Person.UserId;
        _otherPatientUserId = otherPatient.Person.UserId;
        _doctorUserId = doctor.Person.UserId;
        _patientName = patient.Person.FullName;
        _patientEmail = patient.Person.User.Email;
        _patientCpf = patient.Person.CPF;
        _doctorName = doctor.Person.FullName;
        _olderPaymentId = older.Id;
        _newerPaymentId = newer.Id;
    }

    private void AuthenticateAs(Guid userId, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwtService.GenerateAccessToken(userId.ToString(), role);

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<Person> GetPersonFromDb(Guid userId)
    {
        using var scope = CreateScope();
        var db = CreateDbContext(scope);
        return await db.People.AsNoTracking().FirstAsync(p => p.UserId == userId);
    }


    [Fact]
    public async Task GetProfile_AsPatient_ReturnsOwnData()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync(ProfileUrl);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Status: {response.StatusCode} | Body: {content}");

        var body = await response.Content.ReadFromJsonAsync<PatientProfileOutput>();
        Assert.NotNull(body);
        Assert.Equal(_patientName, body.FullName);
        Assert.Equal(_patientEmail, body.Email);
        Assert.Equal(_patientCpf, body.Cpf);
        Assert.False(body.HasPhoto);
    }

    [Fact]
    public async Task GetProfile_AsDoctor_ReturnsForbidden()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await Client.GetAsync(ProfileUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_WithoutToken_ReturnsUnauthorized()
    {
        Client.DefaultRequestHeaders.Authorization = null;

        var response = await Client.GetAsync(ProfileUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }


    [Fact]
    public async Task UpdateProfile_AsPatient_SavesEditableFields()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.PutAsJsonAsync(ProfileUrl, new
        {
            fullName = "  Nome Atualizado  ",
            socialName = "Social",
            phone = "41999990000",
            phone2 = ""
        });
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.NoContent, $"Status: {response.StatusCode} | Body: {content}");

        var person = await GetPersonFromDb(_patientUserId);
        Assert.Equal("Nome Atualizado", person.FullName);
        Assert.Equal("Social", person.SocialName);
        Assert.Equal("41999990000", person.Phone);
        Assert.Null(person.Phone2);
        Assert.Equal(_patientCpf, person.CPF);
    }

    [Fact]
    public async Task UpdateProfile_WithInvalidPhone_ReturnsBadRequestAndKeepsData()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.PutAsJsonAsync(ProfileUrl, new { fullName = "Outro Nome", phone = "(41) 9999" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var person = await GetPersonFromDb(_patientUserId);
        Assert.Equal(_patientName, person.FullName);
    }

    [Fact]
    public async Task UpdateProfile_DoesNotTouchOtherPatient()
    {
        var before = await GetPersonFromDb(_otherPatientUserId);
        AuthenticateAs(_patientUserId, "PATIENT");

        await Client.PutAsJsonAsync(ProfileUrl, new { fullName = "Nome Atualizado", phone = "41999990000" });

        var after = await GetPersonFromDb(_otherPatientUserId);
        Assert.Equal(before.FullName, after.FullName);
        Assert.Equal(before.Phone, after.Phone);
    }


    [Fact]
    public async Task GetPayments_AsPatient_ReturnsOnlyOwnPaymentsNewestFirst()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync(PaymentsUrl);
        var content = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"Status: {response.StatusCode} | Body: {content}");

        var body = await response.Content.ReadFromJsonAsync<GetPatientPaymentsOutput>(Json);
        Assert.NotNull(body);
        Assert.Equal(2, body.TotalCount);
        Assert.Equal([_newerPaymentId, _olderPaymentId], body.Items.Select(i => i.PaymentId));

        var refunded = body.Items[0];
        Assert.Equal(PaymentStatus.Refunded, refunded.Status);
        Assert.Equal(200m, refunded.Amount);
        Assert.Equal("5555", refunded.CardLastFour);
        Assert.NotNull(refunded.RefundedAt);
        Assert.Equal(_doctorName, refunded.DoctorName);

        Assert.Equal(PaymentStatus.Captured, body.Items[1].Status);
    }

    [Fact]
    public async Task GetPayments_Paged_ReturnsRequestedPage()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var body = await Client.GetFromJsonAsync<GetPatientPaymentsOutput>($"{PaymentsUrl}?page=2&pageSize=1", Json);

        Assert.NotNull(body);
        Assert.Equal(2, body.TotalCount);
        Assert.Single(body.Items);
        Assert.Equal(_olderPaymentId, body.Items[0].PaymentId);
    }

    [Fact]
    public async Task GetPayments_WithInvalidPageSize_ReturnsBadRequest()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync($"{PaymentsUrl}?pageSize=0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetPayments_AsDoctor_ReturnsForbidden()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await Client.GetAsync(PaymentsUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
