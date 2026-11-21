using Medora.Application.Configuration;
using Medora.Application.Interfaces.Data;
using Medora.Infrastructure.Configuration;
using Medora.Worker;
using Medora.Worker.Jobs.Configuration;
using Medora.Worker.Observability;
using Medora.Worker.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);


builder.Services.AddHostedService<EmailWorker>();
builder.Services.AddHostedService<SignatureWorker>();
builder.Services.AddHostedService<SignatureReconciliationWorker>();
builder.Services.AddHostedService<DoctorVerificationWorker>();
builder.Services.AddHostedService<DoctorRegistrationVerificationWorker>();
builder.Services.AddHostedService<JobTriggerWorker>();

builder.Services.AddSingleton<WorkerMetrics>();

builder.Services.ConfigureJobs(builder.Configuration);
builder.Services.AddHostedService<PushNotificationWorker>();

var host = builder.Build();
await host.Services.GetRequiredService<IMessageTopologyService>().DeclareQueuesAsync(CancellationToken.None);
host.Run();