using System.Linq.Expressions;
using CrudProductos.Application.Abstractions.Data;
using CrudProductos.Application.Common;
using CrudProductos.Application.Productos;
using CrudProductos.Domain.Productos;
using CrudProductos.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CrudProductos.Infrastructure.ReadModels;

internal sealed class ProductosReadStore(ProductosDbContext db) : IProductosReadStore
{
    private const string CaracterEscape = "\\";

    private static readonly Expression<Func<Producto, ProductoResponse>> AResponse = p => new ProductoResponse(
        p.Id, p.Nombre, p.Descripcion, p.Marca, p.Precio, p.Stock,
        p.UnidadMedida, p.Estado, p.FechaCreacion, p.FechaActualizacion);

    public Task<ProductoResponse?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
        => db.Productos.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(AResponse)
            .FirstOrDefaultAsync(ct);

    public async Task<ResultadoPaginado<ProductoResponse>> ListarAsync(FiltroProductos filtro, CancellationToken ct = default)
    {
        var query = db.Productos.AsNoTracking();

        if (filtro.Busqueda is not null)
        {
            // Se escapan % y _ para que el texto del usuario se busque literal y no como comodin.
            var patron = $"%{EscaparLike(filtro.Busqueda)}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Nombre, patron, CaracterEscape) ||
                EF.Functions.ILike(p.Marca, patron, CaracterEscape) ||
                (p.Descripcion != null && EF.Functions.ILike(p.Descripcion, patron, CaracterEscape)));
        }

        if (filtro.Marca is not null)
            query = query.Where(p => p.Marca == filtro.Marca);

        if (filtro.Estado is { } estado)
            query = query.Where(p => p.Estado == estado);

        if (filtro.UnidadMedida is { } unidad)
            query = query.Where(p => p.UnidadMedida == unidad);

        if (filtro.PrecioMinimo is { } minimo)
            query = query.Where(p => p.Precio >= minimo);

        if (filtro.PrecioMaximo is { } maximo)
            query = query.Where(p => p.Precio <= maximo);

        var totalElementos = await query.CountAsync(ct);

        var elementos = await Ordenar(query, filtro.OrdenarPor, filtro.Descendente)
            .Skip((filtro.Pagina - 1) * filtro.TamanoPagina)
            .Take(filtro.TamanoPagina)
            .Select(AResponse)
            .ToListAsync(ct);

        return new ResultadoPaginado<ProductoResponse>(elementos, filtro.Pagina, filtro.TamanoPagina, totalElementos);
    }

    /// <summary>Orden determinista: siempre desempata por Id para que la paginacion sea estable.</summary>
    private static IQueryable<Producto> Ordenar(IQueryable<Producto> query, CampoOrdenProducto campo, bool descendente)
    {
        IOrderedQueryable<Producto> ordenada = (campo, descendente) switch
        {
            (CampoOrdenProducto.Precio, false) => query.OrderBy(p => p.Precio),
            (CampoOrdenProducto.Precio, true) => query.OrderByDescending(p => p.Precio),
            (CampoOrdenProducto.Stock, false) => query.OrderBy(p => p.Stock),
            (CampoOrdenProducto.Stock, true) => query.OrderByDescending(p => p.Stock),
            (CampoOrdenProducto.FechaCreacion, false) => query.OrderBy(p => p.FechaCreacion),
            (CampoOrdenProducto.FechaCreacion, true) => query.OrderByDescending(p => p.FechaCreacion),
            (_, true) => query.OrderByDescending(p => p.Nombre),
            _ => query.OrderBy(p => p.Nombre)
        };

        return ordenada.ThenBy(p => p.Id);
    }

    private static string EscaparLike(string texto)
        => texto
            .Replace(CaracterEscape, CaracterEscape + CaracterEscape)
            .Replace("%", CaracterEscape + "%")
            .Replace("_", CaracterEscape + "_");
}
