using CrudProductos.Domain.Common;

namespace CrudProductos.Domain.Productos;

/// <summary>Catalogo de errores del agregado Producto, con codigos estables.</summary>
public static class ProductoErrores
{
    public static Error NoEncontrado(Guid id) =>
        Error.NoEncontrado("Producto.NoEncontrado", $"No existe un producto con id '{id}'.");

    public static Error Duplicado(string nombre, string marca) =>
        Error.Conflicto("Producto.Duplicado", $"Ya existe un producto '{nombre}' de la marca '{marca}'.");

    public static readonly Error Inactivo = Error.Conflicto(
        "Producto.Inactivo",
        "El producto esta inactivo y no puede modificarse. Activelo primero.");

    public static readonly Error NombreObligatorio =
        Error.Validacion("Producto.NombreObligatorio", "El nombre del producto es obligatorio.");

    public static readonly Error NombreMuyLargo = Error.Validacion(
        "Producto.NombreMuyLargo",
        $"El nombre no puede superar {ProductoReglas.NombreLongitudMaxima} caracteres.");

    public static readonly Error DescripcionMuyLarga = Error.Validacion(
        "Producto.DescripcionMuyLarga",
        $"La descripcion no puede superar {ProductoReglas.DescripcionLongitudMaxima} caracteres.");

    public static readonly Error MarcaObligatoria =
        Error.Validacion("Producto.MarcaObligatoria", "La marca del producto es obligatoria.");

    public static readonly Error MarcaMuyLarga = Error.Validacion(
        "Producto.MarcaMuyLarga",
        $"La marca no puede superar {ProductoReglas.MarcaLongitudMaxima} caracteres.");

    public static readonly Error PrecioInvalido = Error.Validacion(
        "Producto.PrecioInvalido",
        $"El precio debe ser mayor a cero y tener como maximo {ProductoReglas.PrecioEscala} decimales.");

    public static readonly Error StockNegativo =
        Error.Validacion("Producto.StockNegativo", "El stock no puede ser negativo.");

    public static readonly Error UnidadMedidaInvalida =
        Error.Validacion("Producto.UnidadMedidaInvalida", "La unidad de medida no es valida.");
}
