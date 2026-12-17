using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CrudProductos.Api.ExceptionHandling;

/// <summary>
/// Ultima barrera: convierte cualquier excepcion en ProblemDetails sin exponer detalles internos
/// (stack trace, SQL, nombres de tablas o tipos). El detalle completo queda solo en el log,
/// correlacionado por traceId / correlationId.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int StatusClientClosedRequest = 499;

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusClientClosedRequest;
            return true;
        }

        var problem = Mapear(exception);
        Registrar(context, exception, problem.Status!.Value);

        if (problem.Status == StatusCodes.Status503ServiceUnavailable)
            context.Response.Headers.RetryAfter = "10";

        context.Response.StatusCode = problem.Status.Value;

        // No se pasa la excepcion al contexto: asi ningun writer puede serializarla.
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem
        });
    }

    private static ProblemDetails Mapear(Exception exception) => exception switch
    {
        ValidationException ve => new HttpValidationProblemDetails(AgruparErrores(ve))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Uno o mas campos no son validos",
            Detail = "Revise el diccionario 'errors' para ver el detalle por campo."
        },

        BadHttpRequestException bad => new ProblemDetails
        {
            Status = bad.StatusCode,
            Title = "Solicitud invalida",
            Detail = DescribirSolicitudInvalida(bad)
        },

        DbUpdateConcurrencyException => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflicto de concurrencia",
            Detail = "El recurso fue modificado por otra operacion. Vuelva a consultarlo e intente de nuevo."
        },

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflicto de datos",
            Detail = "Ya existe un producto con el mismo nombre y marca."
        },

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } => new ProblemDetails
        {
            Status = StatusCodes.Status422UnprocessableEntity,
            Title = "Regla de negocio no cumplida",
            Detail = "Los datos no cumplen las restricciones del producto."
        },

        _ when EsBaseDeDatosNoDisponible(exception) => new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = "Servicio temporalmente no disponible",
            Detail = "No fue posible completar la operacion. Intente nuevamente en unos segundos."
        },

        _ => new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Error interno del servidor",
            Detail = "Ocurrio un error inesperado. Si persiste, informe el traceId al soporte."
        }
    };

    private void Registrar(HttpContext context, Exception exception, int status)
    {
        var metodo = context.Request.Method;
        var ruta = context.Request.Path.Value;

        if (status >= StatusCodes.Status500InternalServerError && status != StatusCodes.Status503ServiceUnavailable)
            logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", metodo, ruta);
        else if (status == StatusCodes.Status503ServiceUnavailable)
            logger.LogError(exception, "Base de datos no disponible en {Metodo} {Ruta}", metodo, ruta);
        else if (status == StatusCodes.Status409Conflict || status == StatusCodes.Status422UnprocessableEntity)
            logger.LogWarning("Restriccion de base de datos violada en {Metodo} {Ruta}: {Tipo}", metodo, ruta, exception.GetType().Name);
        // 400: el log de la peticion HTTP ya lo registra como Warning; no se duplica.
    }

    /// <summary>Claves en camelCase para que coincidan con los nombres del JSON.</summary>
    private static Dictionary<string, string[]> AgruparErrores(ValidationException ve)
        => ve.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

    /// <summary>Indica que campo del JSON fallo, sin exponer el mensaje interno del serializador.</summary>
    private static string DescribirSolicitudInvalida(BadHttpRequestException bad)
    {
        if (bad.StatusCode == StatusCodes.Status415UnsupportedMediaType)
            return "El cuerpo debe enviarse como application/json.";

        for (var actual = bad.InnerException; actual is not null; actual = actual.InnerException)
        {
            if (actual is JsonException json)
            {
                return string.IsNullOrEmpty(json.Path) || json.Path == "$"
                    ? "El cuerpo de la solicitud no es un JSON valido."
                    : $"El valor del campo '{json.Path.TrimStart('$', '.')}' no es valido o tiene un formato incorrecto.";
            }
        }

        return "La solicitud no tiene un formato valido. Revise el cuerpo, los parametros y la ruta.";
    }

    private static bool EsBaseDeDatosNoDisponible(Exception exception)
    {
        for (var actual = exception; actual is not null; actual = actual.InnerException)
        {
            switch (actual)
            {
                case PostgresException pg when pg.SqlState is PostgresErrorCodes.AdminShutdown
                    or PostgresErrorCodes.CrashShutdown
                    or PostgresErrorCodes.CannotConnectNow
                    or PostgresErrorCodes.TooManyConnections:
                    return true;
                case PostgresException:
                    continue;
                case NpgsqlException:
                case TimeoutException:
                    return true;
            }
        }

        return false;
    }
}
