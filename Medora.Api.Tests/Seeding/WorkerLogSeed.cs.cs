using System.Net;
using System.Text.Json;
using Bogus;
using Medora.Domain.Enums;
using Medora.Domain.Models;
using Medora.Infrastructure.Data.EF;
using Microsoft.EntityFrameworkCore;

namespace Medora.Api.Tests.Seeding;

public static class WorkerLogSeed
{
    private const string Source = "DoctorVerificationWorker";

    public static async Task SeedWorkerLogsAsync(AppDbContext db)
    {
        if (await db.WorkerEventLogs.AnyAsync())
            return;

        var doctorIds = await db.Doctors.Select(d => d.Id).Take(12).ToListAsync();
        if (doctorIds.Count == 0)
            return;

        var faker = new Faker("pt_BR");
        var now = DateTimeOffset.UtcNow;

        foreach (var doctorId in doctorIds)
        {
            var correlationId = Guid.NewGuid().ToString("N");
            var at = now.AddDays(-faker.Random.Double(0.5, 7));
            var outcome = faker.Random.WeightedRandom(
                ["succeeded", "retry-then-succeeded", "still-retrying", "failed"],
                [0.5f, 0.25f, 0.15f, 0.1f]);

            switch (outcome)
            {
                case "succeeded":
                    Add(db, at, WorkerEventType.VerificationSucceeded, "Information", doctorId, correlationId,
                        retryCount: 0, durationMs: faker.Random.Long(800, 4500));
                    break;

                case "retry-then-succeeded":
                    AddRetry(db, faker, at, doctorId, correlationId, attempt: 1);
                    Add(db, at.AddHours(1), WorkerEventType.VerificationSucceeded, "Information", doctorId, correlationId,
                        retryCount: 1, durationMs: faker.Random.Long(1500, 6000));
                    break;

                case "still-retrying":
                    for (var attempt = 1; attempt <= 3; attempt++)
                        AddRetry(db, faker, at.AddHours((attempt - 1) * 6), doctorId, correlationId, attempt);
                    break;

                case "failed":
                    Add(db, at, WorkerEventType.VerificationFailed, "Error", doctorId, correlationId,
                        retryCount: 0, durationMs: faker.Random.Long(500, 2500),
                        exception: Thrown(new InvalidOperationException(
                            "O conselho retornou um registro com situação incompatível com o cadastro.")));
                    break;
            }
        }

        // mensagem malformada: sem médico, testa os eventos que não estão ligados a ninguém
        Add(db, now.AddDays(-2), WorkerEventType.InvalidPayload, "Warning", doctorId: null,
            Guid.NewGuid().ToString("N"), retryCount: 0, durationMs: 3);

        await db.SaveChangesAsync();
    }

    private static void AddRetry(AppDbContext db, Faker faker, DateTimeOffset at, Guid doctorId, string correlationId, int attempt)
    {
        var properties = JsonSerializer.Serialize(new
        {
            FirstInconclusiveAt = at.AddHours(-(attempt - 1) * 6),
            NextAttemptAt = at.AddHours(6),
        });

        Add(db, at, WorkerEventType.VerificationRetryScheduled, "Warning", doctorId, correlationId,
            retryCount: attempt, durationMs: faker.Random.Long(20_000, 30_000),
            exception: Thrown(new HttpRequestException(
                "O serviço de consulta do conselho está indisponível.", null, HttpStatusCode.ServiceUnavailable)),
            properties: properties);
    }

    private static void Add(
        AppDbContext db, DateTimeOffset createdAt, WorkerEventType type, string level,
        Guid? doctorId, string correlationId, int retryCount, long durationMs,
        Exception? exception = null, string? properties = null)
    {
        var deliveryTag = (ulong)Random.Shared.NextInt64(1, 100_000);

        var log = WorkerEventLog.Create(Source, type, level, doctorId, correlationId, deliveryTag,
            retryCount, durationMs, exception, properties);

        db.WorkerEventLogs.Add(log);

        db.Entry(log).Property(l => l.CreatedAt).CurrentValue = createdAt;
    }

    private static Exception Thrown(Exception exception)
    {
        try
        {
            throw exception;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }
}