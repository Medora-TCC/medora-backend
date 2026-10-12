using Quartz;

namespace Medora.Worker.Jobs.Configuration;

public static class JobsConfig
{
    public static void ConfigureJobs(this IServiceCollection services)
    {
        services.AddQuartz(q =>
        {
            var key = new JobKey(nameof(EnqueueExpiredVerificationsJob));
            q.AddJob<EnqueueExpiredVerificationsJob>(opts => { opts.WithIdentity(key); });

            q.AddTrigger(t => t
                .ForJob(key)
                .WithIdentity($"{key.Name}-trigger")
                .StartNow()
                .WithCronSchedule("0 0 3 1/3 * ?", x => x
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireInstruction(CronTriggerMisfireInstruction.FireAndProceed))
            );
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
    }
}