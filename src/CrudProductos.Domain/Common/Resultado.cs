using System.Diagnostics.CodeAnalysis;

namespace CrudProductos.Domain.Common;

/// <summary>
/// Patron Result: los errores esperados (no encontrado, duplicado, regla violada) se devuelven
/// como valor en lugar de lanzar excepciones. Las excepciones quedan solo para lo inesperado.
/// </summary>
public class Resultado
{
    protected Resultado(bool esExitoso, Error? error)
    {
        if (esExitoso && error is not null)
            throw new ArgumentException("Un resultado exitoso no puede tener error.", nameof(error));
        if (!esExitoso && error is null)
            throw new ArgumentNullException(nameof(error), "Un resultado fallido debe tener error.");

        EsExitoso = esExitoso;
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool EsExitoso { get; }

    [MemberNotNullWhen(true, nameof(Error))]
    public bool EsFallido => !EsExitoso;

    public Error? Error { get; }

    public static Resultado Exito() => new(true, null);

    public static Resultado Fallo(Error error) => new(false, error);

    public static Resultado<T> Exito<T>(T valor) => new(valor, true, null);

    public static Resultado<T> Fallo<T>(Error error) => new(default, false, error);

    public static implicit operator Resultado(Error error) => Fallo(error);
}

public sealed class Resultado<T> : Resultado
{
    private readonly T? _valor;

    internal Resultado(T? valor, bool esExitoso, Error? error) : base(esExitoso, error)
        => _valor = valor;

    /// <summary>Valor del resultado. Solo es accesible si <see cref="Resultado.EsExitoso"/> es true.</summary>
    public T Valor => EsExitoso
        ? _valor!
        : throw new InvalidOperationException("No se puede leer el valor de un resultado fallido.");

    public static implicit operator Resultado<T>(T valor) => Exito(valor);

    public static implicit operator Resultado<T>(Error error) => Fallo<T>(error);
}
