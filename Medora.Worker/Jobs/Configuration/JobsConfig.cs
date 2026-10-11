using Medora.Worker.Workers;
using Quartz;

namespace Medora.Worker.Jobs.Configuration;

public static class JobsConfig
{
    public static IServiceCollection ConfiureJobs(this IServiceCollection services)
    {
        services.AddQuartz(q =>
        {
            var key = new JobKey(nameof(EnqueueExpiredVerificationsJob));
            q.AddJob<EnqueueExpiredVerificationsJob>(opts => { opts.WithIdentity(key); });

            q.AddTrigger(t => t
                .ForJob(key)
                .WithIdentity($"{key.Name}-trigger")
                .StartNow()
                .WithSimpleSchedule(s => s
                    .WithInterval(TimeSpan.FromDays(3))
                    .RepeatForever()
                    .WithMisfireInstruction(SimpleTriggerMisfireInstruction.FireNow)
                ));
            
            
        });
        
        services.AddQuartzHostedService(q => q.WaitForJobsToComplete = true);
        
        return services;
    }
}