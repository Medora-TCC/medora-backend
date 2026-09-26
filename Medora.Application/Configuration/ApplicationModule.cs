using System.Globalization;
using System.Reflection;
using FluentValidation;
using Medora.Application.ApplicationServices;
using Medora.Application.Caching;
using Medora.Application.Interfaces.Services.Communication;
using Medora.Application.Interfaces.Services.Storage;
using Medora.Application.Interfaces.Services;
using Medora.Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace Medora.Application.Configuration;

public static class ApplicationModule
{
    public static void AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var applicationAssembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(_ => { }, applicationAssembly);

        services.AddValidatorsFromAssembly(applicationAssembly);
        services.AddScoped<IAppointmentStateService, AppointmentStateService>();

        // Use cases e helpers entram por convenção de nomes
        services.Scan(scan => scan
            .FromAssemblies(applicationAssembly)
            .AddClasses(classes => classes.Where(type =>
                type.Name.EndsWith("UseCase") || type.Name.EndsWith("Service") || type.Name.EndsWith("Helper")))
            .AsSelfWithInterfaces()
            .WithScopedLifetime());

        services.AddAvailabilityCache(configuration);

        services.AddScoped(sp => new ClinicalDocumentFreezer(
            sp.GetRequiredService<IFileStorageService>(),
            sp.GetRequiredService<IMessageBus>(),
            sp.GetRequiredService<ILogger<ClinicalDocumentFreezer>>(),
            configuration["Storage:ClinicalBucket"] ?? "medora-clinical"));
    }

    private static void AddAvailabilityCache(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(BuildOptions(configuration));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<DoctorAvailabilityCache>();
        services.AddScoped<DoctorAvailabilityReader>();
    }

    private static DoctorAvailabilityCacheOptions BuildOptions(IConfiguration configuration)
    {
        var defaults = new DoctorAvailabilityCacheOptions();

        return new DoctorAvailabilityCacheOptions
        {
            Ttl = ReadInt(configuration, "Cache:DoctorAvailabilityTtlMinutes") is { } minutes
                ? TimeSpan.FromMinutes(minutes)
                : defaults.Ttl,
            WindowDays = ReadInt(configuration, "Cache:DoctorAvailabilityWindowDays") ?? defaults.WindowDays,
            TimeZoneId = configuration["Cache:DoctorAvailabilityTimeZoneId"] ?? DoctorSchedule.DefaultTimeZoneId
        };
    }

    private static int? ReadInt(IConfiguration configuration, string key) =>
        int.TryParse(configuration[key], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : null;
}
