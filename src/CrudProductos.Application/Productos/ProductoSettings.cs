using System.ComponentModel.DataAnnotations;

namespace CrudProductos.Application.Productos;

/// <summary>
/// Politicas de negocio configurables (seccion "ProductoSettings" de appsettings).
/// Se validan al arrancar: una configuracion invalida impide iniciar la API.
/// </summary>
public sealed class ProductoSettings : IValidatableObject
{
    public const string SectionName = "ProductoSettings";

    public decimal PrecioMinimo { get; init; } = 1_000m;

    public decimal PrecioMaximo { get; init; } = 50_000_000m;

    [Range(1, int.MaxValue)]
    public int StockMaximo { get; init; } = 1_000_000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PrecioMinimo <= 0)
            yield return new ValidationResult("PrecioMinimo debe ser mayor a cero.", [nameof(PrecioMinimo)]);

        if (PrecioMaximo < PrecioMinimo)
            yield return new ValidationResult("PrecioMaximo debe ser mayor o igual a PrecioMinimo.", [nameof(PrecioMaximo)]);
    }
}
