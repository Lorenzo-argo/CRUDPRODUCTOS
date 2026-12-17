using CrudProductos.Domain.Common;

namespace CrudProductos.Domain.Productos;

/// <summary>
/// Agregado Producto. El estado solo cambia mediante metodos que protegen sus invariantes;
/// las propiedades no tienen setters publicos.
/// </summary>
public sealed class Producto : Entity
{
    private Producto() { } // Requerido por EF Core

    public string Nombre { get; private set; } = null!;
    public string? Descripcion { get; private set; }
    public string Marca { get; private set; } = null!;
    public decimal Precio { get; private set; }
    public int Stock { get; private set; }
    public UnidadMedida UnidadMedida { get; private set; }
    public EstadoProducto Estado { get; private set; }
    public DateTime FechaCreacion { get; private set; }
    public DateTime? FechaActualizacion { get; private set; }

    public bool EstaActivo => Estado == EstadoProducto.Activo;

    public static Resultado<Producto> Crear(
        Guid id,
        string nombre,
        string? descripcion,
        string marca,
        decimal precio,
        int stock,
        UnidadMedida unidadMedida,
        DateTime fechaUtc)
    {
        var validacion = Validar(nombre, descripcion, marca, precio, stock, unidadMedida);
        if (validacion.EsFallido)
            return validacion.Error;

        return new Producto
        {
            Id = id,
            Nombre = NormalizarNombre(nombre),
            Descripcion = NormalizarDescripcion(descripcion),
            Marca = NormalizarMarca(marca),
            Precio = precio,
            Stock = stock,
            UnidadMedida = unidadMedida,
            Estado = EstadoProducto.Activo,
            FechaCreacion = fechaUtc
        };
    }

    /// <summary>Reemplazo completo de los datos editables (PUT).</summary>
    public Resultado Actualizar(
        string nombre,
        string? descripcion,
        string marca,
        decimal precio,
        int stock,
        UnidadMedida unidadMedida,
        DateTime fechaUtc)
    {
        if (!EstaActivo)
            return ProductoErrores.Inactivo;

        var validacion = Validar(nombre, descripcion, marca, precio, stock, unidadMedida);
        if (validacion.EsFallido)
            return validacion;

        Nombre = NormalizarNombre(nombre);
        Descripcion = NormalizarDescripcion(descripcion);
        Marca = NormalizarMarca(marca);
        Precio = precio;
        Stock = stock;
        UnidadMedida = unidadMedida;
        FechaActualizacion = fechaUtc;

        return Resultado.Exito();
    }

    /// <summary>Actualizacion parcial (PATCH): los valores null conservan el valor actual.</summary>
    public Resultado ActualizarParcial(
        string? nombre,
        string? descripcion,
        string? marca,
        decimal? precio,
        int? stock,
        UnidadMedida? unidadMedida,
        DateTime fechaUtc)
        => Actualizar(
            nombre ?? Nombre,
            descripcion ?? Descripcion,
            marca ?? Marca,
            precio ?? Precio,
            stock ?? Stock,
            unidadMedida ?? UnidadMedida,
            fechaUtc);

    /// <summary>Baja logica. Es idempotente: desactivar un producto inactivo no es un error.</summary>
    public Resultado Desactivar(DateTime fechaUtc)
    {
        if (Estado == EstadoProducto.Inactivo)
            return Resultado.Exito();

        Estado = EstadoProducto.Inactivo;
        FechaActualizacion = fechaUtc;
        return Resultado.Exito();
    }

    /// <summary>Reactiva un producto dado de baja. Es idempotente.</summary>
    public Resultado Activar(DateTime fechaUtc)
    {
        if (Estado == EstadoProducto.Activo)
            return Resultado.Exito();

        Estado = EstadoProducto.Activo;
        FechaActualizacion = fechaUtc;
        return Resultado.Exito();
    }

    public static string NormalizarNombre(string nombre) => nombre.Trim();

    public static string NormalizarMarca(string marca) => marca.Trim().ToUpperInvariant();

    private static string? NormalizarDescripcion(string? descripcion)
        => string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();

    private static Resultado Validar(
        string nombre, string? descripcion, string marca, decimal precio, int stock, UnidadMedida unidadMedida)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return ProductoErrores.NombreObligatorio;
        if (nombre.Trim().Length > ProductoReglas.NombreLongitudMaxima)
            return ProductoErrores.NombreMuyLargo;
        if (descripcion is not null && descripcion.Trim().Length > ProductoReglas.DescripcionLongitudMaxima)
            return ProductoErrores.DescripcionMuyLarga;
        if (string.IsNullOrWhiteSpace(marca))
            return ProductoErrores.MarcaObligatoria;
        if (marca.Trim().Length > ProductoReglas.MarcaLongitudMaxima)
            return ProductoErrores.MarcaMuyLarga;
        if (precio <= 0 || decimal.Round(precio, ProductoReglas.PrecioEscala) != precio)
            return ProductoErrores.PrecioInvalido;
        if (stock < 0)
            return ProductoErrores.StockNegativo;
        if (!Enum.IsDefined(unidadMedida))
            return ProductoErrores.UnidadMedidaInvalida;

        return Resultado.Exito();
    }
}
