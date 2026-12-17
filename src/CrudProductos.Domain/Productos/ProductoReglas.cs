namespace CrudProductos.Domain.Productos;

/// <summary>
/// Unica fuente de verdad para los limites del producto. La usan el dominio,
/// los validadores y el mapeo de EF Core, asi no quedan numeros duplicados.
/// </summary>
public static class ProductoReglas
{
    public const int NombreLongitudMaxima = 150;
    public const int DescripcionLongitudMaxima = 1000;
    public const int MarcaLongitudMaxima = 100;
    public const int EnumLongitudMaxima = 20;
    public const int PrecioPrecision = 18;
    public const int PrecioEscala = 2;
}
