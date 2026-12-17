namespace CrudProductos.Domain.Productos;

/// <summary>Puerto de escritura del agregado. Las lecturas para la API van por IProductosReadStore.</summary>
public interface IProductoRepository
{
    Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Indica si ya existe otro producto con el mismo nombre (sin distinguir mayusculas) y marca.</summary>
    Task<bool> ExisteNombreYMarcaAsync(string nombre, string marca, Guid? excluirId = null, CancellationToken ct = default);

    void Agregar(Producto producto);
}
