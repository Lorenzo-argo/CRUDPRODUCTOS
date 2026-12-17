using CrudProductos.Api.Contracts;
using CrudProductos.Api.Http;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Application.Common;
using CrudProductos.Application.Productos;
using CrudProductos.Application.Productos.Commands.ActualizarParcialProducto;
using CrudProductos.Application.Productos.Commands.ActualizarProducto;
using CrudProductos.Application.Productos.Commands.CambiarEstadoProducto;
using CrudProductos.Application.Productos.Commands.CrearProducto;
using CrudProductos.Application.Productos.Commands.EliminarProducto;
using CrudProductos.Application.Productos.Queries.ListarProductos;
using CrudProductos.Application.Productos.Queries.ObtenerProductoPorId;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CrudProductos.Api.Endpoints;

/// <summary>
/// Recurso /api/v{version}/productos. Rutas en plural y sin verbos: la accion la indica el metodo HTTP.
/// Los endpoints solo traducen HTTP &lt;-&gt; casos de uso; no contienen logica de negocio.
/// </summary>
public static class ProductosEndpoints
{
    private const string RutaBase = "/api/v{version:apiVersion}/productos";

    public static IEndpointRouteBuilder MapProductosEndpoints(this IEndpointRouteBuilder app)
    {
        var productos = app.NewVersionedApi("Productos");

        var v1 = productos.MapGroup(RutaBase)
            .HasApiVersion(ApiVersiones.V1)
            .WithTags("Productos")
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        v1.MapGet("/", ListarAsync)
            .WithName("ListarProductos")
            .WithSummary("Listar productos")
            .WithDescription(
                "Devuelve una pagina de productos. Por defecto solo los activos (estado=Todos para incluir inactivos). " +
                "Filtros combinables: busqueda (nombre, marca o descripcion), marca, estado, unidadMedida, precioMinimo y precioMaximo. " +
                "Orden: ordenarPor = Nombre | Precio | Stock | FechaCreacion; direccion = asc | desc.")
            .ProducesValidationProblem();

        v1.MapGet("/{id:guid}", ObtenerPorIdAsync)
            .WithName("ObtenerProductoPorId")
            .WithSummary("Obtener un producto por id")
            .WithDescription("Devuelve el producto aunque este inactivo.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        v1.MapPost("/", CrearAsync)
            .WithName("CrearProducto")
            .WithSummary("Crear un producto")
            .WithDescription("Crea un producto activo. Responde 201 con el recurso creado y su URL en el header Location.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        v1.MapPut("/{id:guid}", ActualizarAsync)
            .WithName("ActualizarProducto")
            .WithSummary("Reemplazar un producto")
            .WithDescription("Reemplaza todos los datos editables. Un producto inactivo no puede modificarse (409).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        v1.MapPatch("/{id:guid}", ActualizarParcialAsync)
            .WithName("ActualizarParcialProducto")
            .WithSummary("Actualizar parcialmente un producto")
            .WithDescription("Modifica solo los campos enviados. Debe enviarse al menos uno.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        v1.MapPut("/{id:guid}/estado", CambiarEstadoAsync)
            .WithName("CambiarEstadoProducto")
            .WithSummary("Activar o inactivar un producto")
            .WithDescription("Establece el estado del producto. Es idempotente: repetir la operacion no cambia el resultado.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        v1.MapDelete("/{id:guid}", EliminarAsync)
            .WithName("EliminarProducto")
            .WithSummary("Eliminar (baja logica) un producto")
            .WithDescription("Marca el producto como Inactivo; no se borra fisicamente. Es idempotente y responde 204.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<ResultadoPaginado<ProductoResponse>>> ListarAsync(
        [AsParameters] ListarProductosParametros parametros,
        ISender sender,
        CancellationToken ct)
    {
        var query = new ListarProductosQuery(
            parametros.Busqueda,
            parametros.Marca,
            parametros.Estado,
            parametros.UnidadMedida,
            parametros.PrecioMinimo,
            parametros.PrecioMaximo,
            parametros.OrdenarPor,
            parametros.Direccion,
            parametros.Pagina ?? ListarProductosQuery.PaginaPorDefecto,
            parametros.TamanoPagina ?? ListarProductosQuery.TamanoPaginaPorDefecto);

        return TypedResults.Ok(await sender.Send(query, ct));
    }

    private static async Task<Results<Ok<ProductoResponse>, ProblemHttpResult>> ObtenerPorIdAsync(
        Guid id, ISender sender, CancellationToken ct)
    {
        var resultado = await sender.Send(new ObtenerProductoPorIdQuery(id), ct);
        return resultado.EsExitoso ? TypedResults.Ok(resultado.Valor) : resultado.Error.ToProblem();
    }

    private static async Task<Results<Created<ProductoResponse>, ProblemHttpResult>> CrearAsync(
        CrearProductoRequest request, ISender sender, HttpContext httpContext, CancellationToken ct)
    {
        var command = new CrearProductoCommand(
            request.Nombre, request.Descripcion, request.Marca,
            request.Precio, request.Stock, request.UnidadMedida);

        var resultado = await sender.Send(command, ct);
        if (resultado.EsFallido)
            return resultado.Error.ToProblem();

        // Location = ruta de la coleccion en la version solicitada + id, p. ej. /api/v1/productos/{id}
        var ubicacion = $"{httpContext.Request.PathBase}{httpContext.Request.Path.Value?.TrimEnd('/')}/{resultado.Valor.Id}";
        return TypedResults.Created(ubicacion, resultado.Valor);
    }

    private static async Task<Results<Ok<ProductoResponse>, ProblemHttpResult>> ActualizarAsync(
        Guid id, ActualizarProductoRequest request, ISender sender, CancellationToken ct)
    {
        var command = new ActualizarProductoCommand(
            id, request.Nombre, request.Descripcion, request.Marca,
            request.Precio, request.Stock, request.UnidadMedida);

        var resultado = await sender.Send(command, ct);
        return resultado.EsExitoso ? TypedResults.Ok(resultado.Valor) : resultado.Error.ToProblem();
    }

    private static async Task<Results<Ok<ProductoResponse>, ProblemHttpResult>> ActualizarParcialAsync(
        Guid id, ActualizarParcialProductoRequest request, ISender sender, CancellationToken ct)
    {
        var command = new ActualizarParcialProductoCommand(
            id, request.Nombre, request.Descripcion, request.Marca,
            request.Precio, request.Stock, request.UnidadMedida);

        var resultado = await sender.Send(command, ct);
        return resultado.EsExitoso ? TypedResults.Ok(resultado.Valor) : resultado.Error.ToProblem();
    }

    private static async Task<Results<Ok<ProductoResponse>, ProblemHttpResult>> CambiarEstadoAsync(
        Guid id, CambiarEstadoProductoRequest request, ISender sender, CancellationToken ct)
    {
        var resultado = await sender.Send(new CambiarEstadoProductoCommand(id, request.Estado), ct);
        return resultado.EsExitoso ? TypedResults.Ok(resultado.Valor) : resultado.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> EliminarAsync(
        Guid id, ISender sender, CancellationToken ct)
    {
        var resultado = await sender.Send(new EliminarProductoCommand(id), ct);
        return resultado.EsExitoso ? TypedResults.NoContent() : resultado.Error.ToProblem();
    }
}

/// <summary>Parametros de consulta del listado de productos.</summary>
public sealed class ListarProductosParametros
{
    /// <summary>Texto a buscar en nombre, marca o descripcion (sin distinguir mayusculas).</summary>
    public string? Busqueda { get; set; }

    /// <summary>Marca exacta (sin distinguir mayusculas).</summary>
    public string? Marca { get; set; }

    /// <summary>Activo (por defecto), Inactivo o Todos.</summary>
    public string? Estado { get; set; }

    /// <summary>Unidad de medida: Unidad, Kilogramo, Gramo, Litro, Mililitro, Metro, Caja o Paquete.</summary>
    public string? UnidadMedida { get; set; }

    /// <summary>Precio minimo (inclusive).</summary>
    public decimal? PrecioMinimo { get; set; }

    /// <summary>Precio maximo (inclusive).</summary>
    public decimal? PrecioMaximo { get; set; }

    /// <summary>Campo de orden: Nombre (por defecto), Precio, Stock o FechaCreacion.</summary>
    public string? OrdenarPor { get; set; }

    /// <summary>Direccion del orden: asc (por defecto) o desc.</summary>
    public string? Direccion { get; set; }

    /// <summary>Numero de pagina, desde 1. Por defecto 1.</summary>
    public int? Pagina { get; set; }

    /// <summary>Elementos por pagina, de 1 a 100. Por defecto 10.</summary>
    public int? TamanoPagina { get; set; }
}
