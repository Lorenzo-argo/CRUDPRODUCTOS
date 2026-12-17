using System.Globalization;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Application.Behaviors;
using CrudProductos.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CrudProductos.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registra el mediador, los handlers, los behaviors y los validadores.
    /// <c>ProductoSettings</c> lo registra la capa API desde la configuracion (composition root).
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddScoped<ISender, Sender>();

        var handlers = assembly.GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequestHandler<,>))
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in handlers)
            services.AddScoped(service, implementation);

        // El orden de registro es el orden de ejecucion: Logging envuelve a Validation.
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("es");
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        return services;
    }
}
