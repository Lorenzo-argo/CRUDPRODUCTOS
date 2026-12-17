namespace CrudProductos.Application.Common;

/// <summary>Pagina de resultados con su metadata de paginacion.</summary>
/// <param name="Elementos">Elementos de la pagina actual.</param>
/// <param name="Pagina">Numero de pagina actual (empieza en 1).</param>
/// <param name="TamanoPagina">Cantidad maxima de elementos por pagina.</param>
/// <param name="TotalElementos">Total de elementos que cumplen el filtro.</param>
public sealed record ResultadoPaginado<T>(
    IReadOnlyList<T> Elementos,
    int Pagina,
    int TamanoPagina,
    int TotalElementos)
{
    /// <summary>Total de paginas disponibles.</summary>
    public int TotalPaginas => TamanoPagina > 0
        ? (int)Math.Ceiling(TotalElementos / (double)TamanoPagina)
        : 0;

    /// <summary>Indica si existe una pagina anterior.</summary>
    public bool TieneAnterior => Pagina > 1;

    /// <summary>Indica si existe una pagina siguiente.</summary>
    public bool TieneSiguiente => Pagina < TotalPaginas;
}
