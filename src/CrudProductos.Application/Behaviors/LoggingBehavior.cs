using System.Diagnostics;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Behaviors;

/// <summary>
/// Registra la duracion de cada caso de uso y los errores de negocio que devuelve.
/// Niveles: Debug = ejecucion normal (detalle tecnico), Warning = error de negocio esperado
/// (duplicado, no encontrado, conflicto), Warning tambien si el caso de uso es lento.
/// Los errores inesperados (Error) los registra el GlobalExceptionHandler.
/// </summary>
internal sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private const int UmbralLentoMs = 500;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var nombre = typeof(TRequest).Name;
        var inicio = Stopwatch.GetTimestamp();

        var response = await next();
        var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;

        if (response is Resultado { EsFallido: true } fallo)
        {
            logger.LogWarning("{Request} finalizo con error de negocio {CodigoError} ({TipoError}) en {Ms:N1} ms",
                nombre, fallo.Error!.Codigo, fallo.Error.Tipo, ms);
        }
        else if (ms >= UmbralLentoMs)
        {
            logger.LogWarning("{Request} completado pero lento: {Ms:N1} ms (umbral {UmbralMs} ms)",
                nombre, ms, UmbralLentoMs);
        }
        else
        {
            logger.LogDebug("{Request} completado en {Ms:N1} ms", nombre, ms);
        }

        return response;
    }
}
