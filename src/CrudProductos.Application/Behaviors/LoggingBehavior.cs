using System.Diagnostics;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Behaviors;

/// <summary>Registra la duracion de cada caso de uso y los errores de negocio que devuelve.</summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var nombre = typeof(TRequest).Name;
        var inicio = Stopwatch.GetTimestamp();

        var response = await next();
        var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;

        if (response is Resultado { EsFallido: true } fallo)
        {
            logger.LogInformation("{Request} finalizo con error de negocio {CodigoError} en {Ms:N1} ms",
                nombre, fallo.Error!.Codigo, ms);
        }
        else
        {
            logger.LogDebug("{Request} completado en {Ms:N1} ms", nombre, ms);
        }

        return response;
    }
}
