using CrudProductos.Domain.Productos;

namespace CrudProductos.Application.Productos;

/// <summary>Representacion publica de un producto.</summary>
/// <param name="Id">Identificador unico del producto.</param>
/// <param name="Nombre">Nombre comercial.</param>
/// <param name="Descripcion">Descripcion opcional.</param>
/// <param name="Marca">Marca, normalizada en mayusculas.</param>
/// <param name="Precio">Precio por unidad de medida.</param>
/// <param name="Stock">Cantidad disponible, expresada en la unidad de medida.</param>
/// <param name="UnidadMedida">Unidad en que se mide el stock.</param>
/// <param name="Estado">Activo o Inactivo (baja logica).</param>
/// <param name="FechaCreacion">Fecha de alta en UTC.</param>
/// <param name="FechaActualizacion">Fecha de la ultima modificacion en UTC; null si nunca se modifico.</param>
public sealed record ProductoResponse(
    Guid Id,
    string Nombre,
    string? Descripcion,
    string Marca,
    decimal Precio,
    int Stock,
    UnidadMedida UnidadMedida,
    EstadoProducto Estado,
    DateTime FechaCreacion,
    DateTime? FechaActualizacion);

internal static class ProductoMappings
{
    public static ProductoResponse ToResponse(this Producto p) => new(
        p.Id, p.Nombre, p.Descripcion, p.Marca, p.Precio, p.Stock,
        p.UnidadMedida, p.Estado, p.FechaCreacion, p.FechaActualizacion);
}
