using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Application.Configuration;

public static class ApplicationModule
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(_ => { }, applicationAssembly);

        services.AddValidatorsFromAssembly(applicationAssembly);

        // Use cases e helpers entram por convenção de nomes
        services.Scan(scan => scan
            .FromAssemblies(applicationAssembly)
            .AddClasses(classes => classes.Where(type =>
                type.Name.EndsWith("UseCase") || type.Name.EndsWith("Service") || type.Name.EndsWith("Helper")))
            .AsSelf()
            .WithScopedLifetime());
    }
}
