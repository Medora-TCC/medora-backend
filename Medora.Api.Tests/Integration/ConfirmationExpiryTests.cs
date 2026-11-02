using Medora.Api.Tests.Fakers;
using Medora.Api.Tests.Fakers.Doctor;
using Medora.Api.Tests.Seeding;
using Medora.Application.Interfaces.ExternalApis;
using Medora.Application.Interfaces.Services.Security;
using Medora.Application.UseCases.Appointments.GetPatientAppointments;
using Medora.Application.UseCases.Payments;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Medora.Api.Tests.Integration;

public class ConfirmationExpiryTests : IntegrationTestBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private Guid _patientUserId;
    private long _overdueId;
    private long _recentId;

    protected override async Task SeedAsync(AppDbContext db)
    {
        await SeedData.SeedEssentialsAsync(db);

        var doctor = new DoctorFaker(await db.Roles.FirstAsync(r => r.Name == "DOCTOR")).Generate();
        var patient = new PatientFaker(await db.Roles.FirstAsync(r => r.Name == "PATIENT")).Generate();

        db.Doctors.Add(doctor);
        db.Patients.Add(patient);
        await db.SaveChangesAsync();

        var overdue = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Scheduled).Generate();
        var recent = new AppointmentFaker(doctor, patient, AvailabilityType.Online, AppointmentStatus.Scheduled).Generate();
        recent.ChangeStatus(AppointmentStatus.AwaitingConfirmation);
        overdue.ChangeStatus(AppointmentStatus.AwaitingConfirmation);

        db.Appointments.AddRange(overdue, recent);
        await db.SaveChangesAsync();

        var gateway = Factory.Services.GetRequiredService<IPaymentGateway>();

        foreach (var appointment in new[] { overdue, recent })
        {
            var authorized = await gateway.AuthorizeAsync(appointment.Id, 150m, "tok", 1, "visa", "a@b.com");
            db.Payments.Add(Payment.CreateAuthorized(appointment.Id, 150m, authorized.GatewayPaymentId, "visa", "4242"));
        }

        await db.SaveChangesAsync();

        // O pagamento da primeira foi reservado há 4 dias: passou do prazo de 3 dias.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "Payments" SET "AuthorizedAt" = now() - interval '4 days' WHERE "AppointmentId" = {overdue.Id}""");

        _patientUserId = patient.Person.UserId;
        _overdueId = overdue.Id;
        _recentId = recent.Id;
    }

    [Fact]
    public async Task ExpireDue_CancelsOnlyTheOverdue_AndThePatientSeesWhy()
    {
        using (var scope = Factory.Services.CreateScope())
        {
            var useCase = scope.ServiceProvider.GetRequiredService<ExpireUnconfirmedTeleconsultationsUseCase>();

            Assert.Equal(1, await useCase.ExpireDue(DateTimeOffset.UtcNow));
        }

        using (var scope = Factory.Services.CreateScope())
        {
            var token = scope.ServiceProvider.GetRequiredService<IJwtService>().GenerateAccessToken(_patientUserId.ToString(), "PATIENT");
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var overduePayment = await db.Payments.SingleAsync(p => p.AppointmentId == _overdueId);
            var recentPayment = await db.Payments.SingleAsync(p => p.AppointmentId == _recentId);

            Assert.Equal(PaymentStatus.Cancelled, overduePayment.Status);
            Assert.Equal(PaymentStatus.Authorized, recentPayment.Status);
        }

        var list = await Client.GetFromJsonAsync<GetPatientAppointmentsOutput>("api/appointments/me?filter=All", Json);

        var overdue = Assert.Single(list!.Items, i => i.AppointmentId == _overdueId);
        var recent = Assert.Single(list.Items, i => i.AppointmentId == _recentId);

        Assert.Equal(AppointmentStatus.Canceled, overdue.Status);
        Assert.Equal(CancellationReason.ConfirmationExpired, overdue.CancellationReason);
        Assert.Equal(AppointmentStatus.AwaitingConfirmation, recent.Status);
        Assert.Null(recent.CancellationReason);
    }
}
