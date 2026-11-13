using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Payouts.Dtos;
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

public class PayoutPixKeyControllerTests : IntegrationTestBase
{
    private const string PixKeyUrl = "api/payouts/me/pix-key";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Guid _doctorId;
    private Guid _doctorUserId;
    private Guid _patientUserId;
    private long _openAppointmentId;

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

        var open = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Completed).Generate();
        var closed = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Completed).Generate();

        db.Appointments.AddRange(open, closed);
        await db.SaveChangesAsync();

        var openPayment = Payment.CreateAuthorized(open.Id, 150m, "gw-open", "visa", "4242");
        openPayment.Capture();
        var closedPayment = Payment.CreateAuthorized(closed.Id, 200m, "gw-closed", "visa", "4242");
        closedPayment.Capture();

        db.Payments.AddRange(openPayment, closedPayment);
        await db.SaveChangesAsync();

        db.PayoutClosings.Add(PayoutClosing.Create(doctor.Id, new DateOnly(2099, 1, 1), [PayoutClosingItem.Credit(closedPayment.Id, 200m)]));
        await db.SaveChangesAsync();

        _doctorId = doctor.Id;
        _doctorUserId = doctor.Person.UserId;
        _patientUserId = patient.Person.UserId;
        _openAppointmentId = open.Id;
    }

    private void AuthenticateAs(Guid userId, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var jwtService = scope.ServiceProvider.GetRequiredService<IJwtService>();
        var token = jwtService.GenerateAccessToken(userId.ToString(), role);

        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    [Fact]
    public async Task GetPixKey_NotRegistered_ReturnsNoContent()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var response = await Client.GetAsync(PixKeyUrl);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task SavePixKey_Valid_NormalizesAndReturnsItOnGet()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var saved = await Client.PutAsJsonAsync(PixKeyUrl, new { type = "Cnpj", key = "11.222.333/0001-81" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var pixKey = await Client.GetFromJsonAsync<DoctorPixKey>(PixKeyUrl, Json);

        Assert.Equal(PixKeyType.Cnpj, pixKey!.Type);
        Assert.Equal("1122****0181", pixKey.MaskedKey);
    }

    [Fact]
    public async Task SavePixKey_Invalid_ReturnsBadRequestAndKeepsNothing()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var saved = await Client.PutAsJsonAsync(PixKeyUrl, new { type = "Cnpj", key = "11.111.111/1111-11" });

        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Client.GetAsync(PixKeyUrl)).StatusCode);
    }

    [Fact]
    public async Task SavePixKey_PersonalDataType_IsRejected()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");

        var saved = await Client.PutAsJsonAsync(PixKeyUrl, new { type = "Cpf", key = "529.982.247-25" });

        Assert.Equal(HttpStatusCode.BadRequest, saved.StatusCode);
    }

    [Fact]
    public async Task PixKey_AsPatient_ReturnsForbidden()
    {
        AuthenticateAs(_patientUserId, "PATIENT");

        var response = await Client.GetAsync(PixKeyUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AdminClosing_ShowsTheDoctorPixKeyMasked()
    {
        AuthenticateAs(_doctorUserId, "DOCTOR");
        await Client.PutAsJsonAsync(PixKeyUrl, new { type = "Random", key = "1b1c6650-9e8f-420a-ac0f-a254dbc00318" });

        AuthenticateAs(Guid.NewGuid(), "ADMIN");
        var closings = await Client.GetFromJsonAsync<List<PayoutClosingSummary>>("api/admin/payouts/closings?month=2099-01", Json);

        var closing = Assert.Single(closings!);
        Assert.Equal(PixKeyType.Random, closing.PixKeyType);
        Assert.Equal("1b1c****0318", closing.PixKey);
    }

    [Fact]
    public async Task AdminPreview_ListsTheConsultationsOfTheDoctor()
    {
        AuthenticateAs(Guid.NewGuid(), "ADMIN");

        var preview = await Client.GetFromJsonAsync<List<PayoutPreviewItem>>("api/admin/payouts/preview?month=2100-01", Json);

        var item = Assert.Single(preview!, p => p.DoctorId == _doctorId);
        var consultation = Assert.Single(item.Consultations);
        Assert.Equal(_openAppointmentId, consultation.AppointmentId);
        Assert.Equal(150m, consultation.Amount);
    }
}
