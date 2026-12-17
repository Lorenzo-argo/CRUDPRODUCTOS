using CrudProductos.Application.Abstractions.Data;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Application.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;

namespace CrudProductos.Application.Productos.Queries.ListarProductos;

/// <summary>
/// Listado paginado. Los parametros llegan como texto desde la query string para poder
/// responder con mensajes de validacion claros en vez de un 400 generico de binding.
/// </summary>
public sealed record ListarProductosQuery(
    string? Busqueda = null,
    string? Marca = null,
    string? Estado = null,
    string? UnidadMedida = null,
    decimal? PrecioMinimo = null,
    decimal? PrecioMaximo = null,
    string? OrdenarPor = null,
    string? Direccion = null,
    int Pagina = ListarProductosQuery.PaginaPorDefecto,
    int TamanoPagina = ListarProductosQuery.TamanoPaginaPorDefecto) : IQuery<ResultadoPaginado<ProductoResponse>>
{
    public const int PaginaPorDefecto = 1;
    public const int TamanoPaginaPorDefecto = 10;
    public const int TamanoPaginaMaximo = 100;
    public const int BusquedaLongitudMaxima = 100;
    public const string EstadoTodos = "Todos";
}

internal sealed class ListarProductosQueryValidator : AbstractValidator<ListarProductosQuery>
{
    private static readonly string[] DireccionesValidas = ["asc", "desc"];

    public ListarProductosQueryValidator()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1)
            .WithMessage("La pagina debe ser mayor o igual a 1.");

        RuleFor(x => x.TamanoPagina)
            .InclusiveBetween(1, ListarProductosQuery.TamanoPaginaMaximo)
            .WithMessage($"El tamano de pagina debe estar entre 1 y {ListarProductosQuery.TamanoPaginaMaximo}.");

        RuleFor(x => x.Busqueda)
            .MaximumLength(ListarProductosQuery.BusquedaLongitudMaxima)
            .WithMessage($"La busqueda no puede superar {ListarProductosQuery.BusquedaLongitudMaxima} caracteres.");

        RuleFor(x => x.Marca)
            .MaximumLength(ProductoReglas.MarcaLongitudMaxima)
            .WithMessage($"La marca no puede superar {ProductoReglas.MarcaLongitudMaxima} caracteres.");

        RuleFor(x => x.Estado)
            .Must(e => e!.Equals(ListarProductosQuery.EstadoTodos, StringComparison.OrdinalIgnoreCase)
                       || EsEnumValido<EstadoProducto>(e))
            .When(x => !string.IsNullOrWhiteSpace(x.Estado))
            .WithMessage($"Estado no valido. Valores permitidos: {string.Join(", ", Enum.GetNames<EstadoProducto>())}, {ListarProductosQuery.EstadoTodos}.");

        RuleFor(x => x.UnidadMedida)
            .Must(EsEnumValido<UnidadMedida>)
            .When(x => !string.IsNullOrWhiteSpace(x.UnidadMedida))
            .WithMessage($"Unidad de medida no valida. Valores permitidos: {string.Join(", ", Enum.GetNames<UnidadMedida>())}.");

        RuleFor(x => x.PrecioMinimo)
            .GreaterThanOrEqualTo(0m).When(x => x.PrecioMinimo is not null)
            .WithMessage("El precio minimo no puede ser negativo.");

        RuleFor(x => x.PrecioMaximo)
            .GreaterThanOrEqualTo(x => x.PrecioMinimo!.Value)
            .When(x => x.PrecioMinimo is not null && x.PrecioMaximo is not null)
            .WithMessage("El precio maximo debe ser mayor o igual al precio minimo.");

        RuleFor(x => x.OrdenarPor)
            .Must(EsEnumValido<CampoOrdenProducto>)
            .When(x => !string.IsNullOrWhiteSpace(x.OrdenarPor))
            .WithMessage($"Campo de orden no valido. Valores permitidos: {string.Join(", ", Enum.GetNames<CampoOrdenProducto>())}.");

        RuleFor(x => x.Direccion)
            .Must(d => DireccionesValidas.Contains(d!.Trim().ToLowerInvariant()))
            .When(x => !string.IsNullOrWhiteSpace(x.Direccion))
            .WithMessage("Direccion no valida. Valores permitidos: asc, desc.");
    }

    // Solo nombres: se rechazan valores numericos como "1" o "99" que Enum.TryParse aceptaria.
    internal static bool EsEnumValido<TEnum>(string? valor) where TEnum : struct, Enum
        => !string.IsNullOrWhiteSpace(valor)
           && Enum.GetNames<TEnum>().Any(n => n.Equals(valor.Trim(), StringComparison.OrdinalIgnoreCase));
}

internal sealed class ListarProductosQueryHandler(IProductosReadStore readStore)
    : IQueryHandler<ListarProductosQuery, ResultadoPaginado<ProductoResponse>>
{
    public Task<ResultadoPaginado<ProductoResponse>> Handle(ListarProductosQuery query, CancellationToken ct)
    {
        var filtro = new FiltroProductos(
            Busqueda: string.IsNullOrWhiteSpace(query.Busqueda) ? null : query.Busqueda.Trim(),
            Marca: string.IsNullOrWhiteSpace(query.Marca) ? null : Producto.NormalizarMarca(query.Marca),
            Estado: ResolverEstado(query.Estado),
            UnidadMedida: ParsearOpcional<UnidadMedida>(query.UnidadMedida),
            PrecioMinimo: query.PrecioMinimo,
            PrecioMaximo: query.PrecioMaximo,
            OrdenarPor: ParsearOpcional<CampoOrdenProducto>(query.OrdenarPor) ?? CampoOrdenProducto.Nombre,
            Descendente: string.Equals(query.Direccion?.Trim(), "desc", StringComparison.OrdinalIgnoreCase),
            Pagina: query.Pagina,
            TamanoPagina: query.TamanoPagina);

        return readStore.ListarAsync(filtro, ct);
    }

    /// <summary>Por defecto solo se listan productos activos; "Todos" quita el filtro.</summary>
    private static EstadoProducto? ResolverEstado(string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return EstadoProducto.Activo;

        return estado.Trim().Equals(ListarProductosQuery.EstadoTodos, StringComparison.OrdinalIgnoreCase)
            ? null
            : ParsearOpcional<EstadoProducto>(estado);
    }

    private static TEnum? ParsearOpcional<TEnum>(string? valor) where TEnum : struct, Enum
        => !string.IsNullOrWhiteSpace(valor) && Enum.TryParse<TEnum>(valor.Trim(), ignoreCase: true, out var r)
            ? r
            : null;
}
