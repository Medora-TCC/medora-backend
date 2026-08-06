using Medora.Application.Configuration;
using Medora.Infrastructure.Configuration;
using Medora.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);

var host = builder.Build();
host.Run();