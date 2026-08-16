using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Medora.Api.Tests.Configuration;

public class DependencyInjectionTests(CustomWebAppFactory factory) : IClassFixture<CustomWebAppFactory>
{
    [Fact]
    public void EveryControllerDependencyIsRegistered()
    {
        var isService = factory.Services.GetRequiredService<IServiceProviderIsService>();

        var controllers = factory.Services
            .GetRequiredService<IActionDescriptorCollectionProvider>()
            .ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Select(descriptor => descriptor.ControllerTypeInfo.AsType())
            .Distinct()
            .ToList();

        Assert.NotEmpty(controllers);

        var missing = controllers
            .SelectMany(controller => controller
                .GetConstructors()
                .SelectMany(constructor => constructor.GetParameters())
                .Select(parameter => new { Controller = controller.Name, parameter.ParameterType }))
            .Where(dependency => !isService.IsService(dependency.ParameterType))
            .Select(dependency => $"{dependency.Controller} depende de {dependency.ParameterType.Name}, que não está registrado")
            .ToList();

        Assert.Empty(missing);
    }
}
