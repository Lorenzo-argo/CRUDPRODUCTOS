using CrudProductos.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CrudProductos.Api.Http;

/// <summary>Traduce errores de negocio a respuestas ProblemDetails con el status code correcto.</summary>
internal static class ResultadoHttpExtensions
{
    public static ProblemHttpResult ToProblem(this Error error)
    {
        var (status, titulo) = error.Tipo switch
        {
            TipoError.Validacion => (StatusCodes.Status400BadRequest, "Datos de entrada invalidos"),
            TipoError.NoEncontrado => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            TipoError.Conflicto => (StatusCodes.Status409Conflict, "Conflicto con el estado del recurso"),
            TipoError.ReglaDeNegocio => (StatusCodes.Status422UnprocessableEntity, "Regla de negocio no cumplida"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
        };

        return TypedResults.Problem(
            statusCode: status,
            title: titulo,
            detail: error.Mensaje,
            extensions: new Dictionary<string, object?> { ["codigo"] = error.Codigo });
    }
}
