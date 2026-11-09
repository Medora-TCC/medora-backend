using Quartz;

namespace Medora.Worker.Jobs.Configuration;

public static class JobsConfig
{
    private const string DefaultVerificationCron = "0 0 * * * ?";

    public static void ConfigureJobs(this IServiceCollection services, IConfiguration configuration)
    {
        var cron = configuration["Jobs:EnqueueExpiredVerifications:Cron"] ?? DefaultVerificationCron;

        try
        {
            _ = new CronExpression(cron);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                $"Jobs:EnqueueExpiredVerifications:Cron inválido: '{cron}'.", ex);
        }

        services.AddQuartz(q =>
        {
            var key = new JobKey(nameof(EnqueueExpiredVerificationsJob));
            q.AddJob<EnqueueExpiredVerificationsJob>(opts => { opts.WithIdentity(key); });

            q.AddTrigger(t => t
                .ForJob(key)
                .WithIdentity($"{key.Name}-startup-trigger")
                .StartNow()
            );

            q.AddTrigger(t => t
                .ForJob(key)
                .WithIdentity($"{key.Name}-cron-trigger")
                .WithCronSchedule(cron, c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing))
            );
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
    }
}
