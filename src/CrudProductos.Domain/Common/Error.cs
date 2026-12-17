namespace CrudProductos.Domain.Common;

/// <summary>Categoria del error. La capa API la traduce al status code HTTP.</summary>
public enum TipoError
{
    Validacion = 1,
    NoEncontrado = 2,
    Conflicto = 3,
    ReglaDeNegocio = 4
}

/// <summary>
/// Error esperado del negocio (no es una excepcion). Tiene un codigo estable que los clientes pueden usar
/// para reaccionar sin depender del texto del mensaje.
/// </summary>
public sealed record Error(string Codigo, string Mensaje, TipoError Tipo)
{
    public static Error Validacion(string codigo, string mensaje) => new(codigo, mensaje, TipoError.Validacion);
    public static Error NoEncontrado(string codigo, string mensaje) => new(codigo, mensaje, TipoError.NoEncontrado);
    public static Error Conflicto(string codigo, string mensaje) => new(codigo, mensaje, TipoError.Conflicto);
    public static Error ReglaDeNegocio(string codigo, string mensaje) => new(codigo, mensaje, TipoError.ReglaDeNegocio);
}
