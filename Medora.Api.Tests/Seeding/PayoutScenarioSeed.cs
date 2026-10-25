using Medora.Api.Tests.Fakers;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace Medora.Api.Tests.Seeding;

/// <summary>
/// Cenário conhecido para demonstrar o fluxo de teleconsulta paga: um administrador e, para o médico
/// medico0.aprovado@medora.dev, teleconsultas aguardando confirmação (além da semana), consultas que já
/// passaram e precisam ser concluídas (uma com relato do paciente), e consultas concluídas no mês
/// anterior para o fechamento do repasse (uma retida pelo administrador). Roda uma vez só.
/// Os ids de gateway são fictícios ("seed_..."): confirmar ou estornar essas consultas no Mercado Pago real falha.
/// </summary>
public static class PayoutScenarioSeed
{
    public const string AdminEmail = "admin@medora.dev";
    private const string DoctorEmail = "medico0.aprovado@medora.dev";

    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(DoctorSchedule.DefaultTimeZoneId);

    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync(u => u.Email == AdminEmail))
            return;

        var doctor = await db.Doctors.Include(d => d.Person)
            .FirstOrDefaultAsync(d => d.Person.User.Email == DoctorEmail);
        var patients = await db.Patients.Include(p => p.Person).OrderBy(p => p.Id).Take(8).ToListAsync();

        if (doctor is null || patients.Count < 8)
            return;

        var adminRole = await db.Roles.FirstAsync(r => r.Name == "ADMIN");
        var admin = new UserFaker(adminRole).RuleFor(u => u.Email, AdminEmail).Generate();
        db.People.Add(new PersonFaker(admin).Generate());
        await db.SaveChangesAsync();

        var price = doctor.TeleconsultationPrice ?? 150m;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZone));
        var previousMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-1);

        var scenarios = new (int Patient, DateOnly Day, int Hour, Scenario Kind)[]
        {
            (0, today.AddDays(10), 14, Scenario.AwaitingConfirmation),
            (1, today.AddDays(18), 9, Scenario.AwaitingConfirmation),
            (2, today.AddDays(-2), 15, Scenario.ToComplete),
            (3, today.AddDays(-4), 10, Scenario.ToCompleteWithIssue),
            (4, previousMonth.AddDays(4), 14, Scenario.Completed),
            (5, previousMonth.AddDays(11), 11, Scenario.Completed),
            (6, previousMonth.AddDays(18), 16, Scenario.Completed),
            (7, previousMonth.AddDays(25), 10, Scenario.CompletedHeld),
        };

        var created = new List<(Appointment Appointment, Scenario Kind, Patient Patient)>();

        foreach (var (patientIndex, day, hour, kind) in scenarios)
        {
            var patient = patients[patientIndex];
            var appointment = new AppointmentFaker(doctor, patient, AvailabilityType.Online).Generate();
            var start = Local(day, hour);

            appointment.SetPrice(price);
            appointment.ChangeStatus(kind switch
            {
                Scenario.AwaitingConfirmation => AppointmentStatus.AwaitingConfirmation,
                Scenario.ToComplete or Scenario.ToCompleteWithIssue => AppointmentStatus.Confirmed,
                _ => AppointmentStatus.Completed
            });

            db.Appointments.Add(appointment);
            // o domínio não agenda no passado: o horário é ajustado direto na entidade rastreada
            db.Entry(appointment).Property(a => a.StartDateTime).CurrentValue = start;
            db.Entry(appointment).Property(a => a.EndDateTime).CurrentValue = start.AddMinutes(30);

            created.Add((appointment, kind, patient));
        }

        await db.SaveChangesAsync();

        foreach (var (appointment, kind, patient) in created)
        {
            db.TeleAppointments.Add(new TeleAppointmentFaker(appointment).Generate());

            var payment = Payment.CreateAuthorized(appointment.Id, price, $"seed_{Guid.NewGuid():N}", "visa", "5682");

            if (kind != Scenario.AwaitingConfirmation)
                payment.Capture();

            if (kind == Scenario.CompletedHeld)
                payment.Hold("Paciente abriu contestação no cartão", admin.Id);

            if (kind == Scenario.ToCompleteWithIssue)
            {
                db.AppointmentIssues.Add(AppointmentIssue.Open(appointment.Id, patient.Id, AppointmentIssueReason.CallDropped));
                payment.Hold("Relato do paciente: Chamada caiu", patient.Person.UserId);
            }

            db.Payments.Add(payment);
        }

        await db.SaveChangesAsync();
    }

    private static DateTimeOffset Local(DateOnly day, int hour)
    {
        var local = day.ToDateTime(new TimeOnly(hour, 0));
        return new DateTimeOffset(local, TimeZone.GetUtcOffset(local)).ToUniversalTime();
    }

    private enum Scenario
    {
        AwaitingConfirmation,
        ToComplete,
        ToCompleteWithIssue,
        Completed,
        CompletedHeld
    }
}
