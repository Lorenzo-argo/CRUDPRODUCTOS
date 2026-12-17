using CrudProductos.Application.Common;
using CrudProductos.Application.Productos;
using CrudProductos.Domain.Productos;

namespace CrudProductos.Application.Abstractions.Data;

/// <summary>Puerto de lectura (lado Query de CQRS): proyecciones sin tracking, directo al DTO.</summary>
public interface IProductosReadStore
{
    Task<ProductoResponse?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);

    Task<ResultadoPaginado<ProductoResponse>> ListarAsync(FiltroProductos filtro, CancellationToken ct = default);
}

public enum CampoOrdenProducto
{
    Nombre = 1,
    Precio = 2,
    Stock = 3,
    FechaCreacion = 4
}

/// <summary>Filtro ya validado y tipado que recibe el read store.</summary>
public sealed record FiltroProductos(
    string? Busqueda,
    string? Marca,
    EstadoProducto? Estado,
    UnidadMedida? UnidadMedida,
    decimal? PrecioMinimo,
    decimal? PrecioMaximo,
    CampoOrdenProducto OrdenarPor,
    bool Descendente,
    int Pagina,
    int TamanoPagina);
