using Quartz;

namespace Medora.Worker.Jobs.Configuration;

public static class JobsConfig
{
    private const string DefaultVerificationCron = "0 0 * * * ?";

    public static void ConfigureJobs(this IServiceCollection services, IConfiguration configuration)
    {
        var cronExpiredVerification = configuration["Jobs:EnqueueExpiredVerifications:Cron"] ?? DefaultVerificationCron;
        var cronRegistrationVerification = configuration["Jobs:EnqueueRegistrationVerifications:Cron"] ?? DefaultVerificationCron;
        

        try
        {
            _ = new CronExpression(cronExpiredVerification);
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                $"Jobs:EnqueueExpiredVerifications:Cron inválido: '{cronExpiredVerification}'.", ex);
        }

        services.AddQuartz(q =>
        {
            var keyExpiredVerification = new JobKey(nameof(EnqueueExpiredVerificationsJob));
            q.AddJob<EnqueueExpiredVerificationsJob>(opts => { opts.WithIdentity(keyExpiredVerification); });

            q.AddTrigger(t => t
                .ForJob(keyExpiredVerification)
                .WithIdentity($"{keyExpiredVerification.Name}-startup-trigger")
                .StartNow()
            );

            q.AddTrigger(t => t
                .ForJob(keyExpiredVerification)
                .WithIdentity($"{keyExpiredVerification.Name}-cron-trigger")
                .WithCronSchedule(cronExpiredVerification, c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing))
            );

            var keyRegistrationVerification = new JobKey(nameof(EnqueuePendingRegistrationsJob));
            q.AddJob<EnqueuePendingRegistrationsJob>(opts => { opts.WithIdentity(keyRegistrationVerification); });
            
            q.AddTrigger(t => t
                .ForJob(keyRegistrationVerification)
                .WithIdentity($"{keyRegistrationVerification.Name}-startup-trigger")
                .StartNow()
            );
            
            q.AddTrigger(t => t
                .ForJob(keyRegistrationVerification)
                .WithIdentity($"{keyRegistrationVerification.Name}-cron-trigger")
                .WithCronSchedule(cronRegistrationVerification, c => c
                    .InTimeZone(TimeZoneInfo.Utc)
                    .WithMisfireInstruction(CronTriggerMisfireInstruction.DoNothing))
            );
        });

        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
    }
}
