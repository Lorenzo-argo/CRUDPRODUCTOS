using CrudProductos.Domain.Productos;
using FluentValidation;

namespace CrudProductos.Application.Productos;

/// <summary>Reglas reutilizables para que crear, reemplazar y actualizar parcialmente validen igual.</summary>
internal static class ReglasValidacionProducto
{
    public static IRuleBuilderOptions<T, string> NombreProducto<T>(this IRuleBuilder<T, string> rule)
        => rule
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("El nombre es obligatorio.")
            .MaximumLength(ProductoReglas.NombreLongitudMaxima)
            .WithMessage($"El nombre no puede superar {ProductoReglas.NombreLongitudMaxima} caracteres.");

    public static IRuleBuilderOptions<T, string?> DescripcionProducto<T>(this IRuleBuilder<T, string?> rule)
        => rule
            .MaximumLength(ProductoReglas.DescripcionLongitudMaxima)
            .WithMessage($"La descripcion no puede superar {ProductoReglas.DescripcionLongitudMaxima} caracteres.");

    public static IRuleBuilderOptions<T, string> MarcaProducto<T>(this IRuleBuilder<T, string> rule)
        => rule
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("La marca es obligatoria.")
            .MaximumLength(ProductoReglas.MarcaLongitudMaxima)
            .WithMessage($"La marca no puede superar {ProductoReglas.MarcaLongitudMaxima} caracteres.");

    public static IRuleBuilderOptions<T, decimal> PrecioProducto<T>(this IRuleBuilder<T, decimal> rule, ProductoSettings settings)
        => rule
            .InclusiveBetween(settings.PrecioMinimo, settings.PrecioMaximo)
            .WithMessage($"El precio debe estar entre {settings.PrecioMinimo:N2} y {settings.PrecioMaximo:N2}.")
            .PrecisionScale(ProductoReglas.PrecioPrecision, ProductoReglas.PrecioEscala, ignoreTrailingZeros: true)
            .WithMessage($"El precio admite como maximo {ProductoReglas.PrecioEscala} decimales.");

    public static IRuleBuilderOptions<T, int> StockProducto<T>(this IRuleBuilder<T, int> rule, ProductoSettings settings)
        => rule
            .InclusiveBetween(0, settings.StockMaximo)
            .WithMessage($"El stock debe estar entre 0 y {settings.StockMaximo}.");

    public static IRuleBuilderOptions<T, UnidadMedida> UnidadMedidaProducto<T>(this IRuleBuilder<T, UnidadMedida> rule)
        => rule
            .IsInEnum()
            .WithMessage($"La unidad de medida es obligatoria. Valores permitidos: {string.Join(", ", Enum.GetNames<UnidadMedida>())}.");
}
