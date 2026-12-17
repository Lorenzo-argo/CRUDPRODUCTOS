using CrudProductos.Domain.Productos;
using Microsoft.EntityFrameworkCore;

namespace CrudProductos.Infrastructure.Persistence;

internal sealed class ProductoRepository(ProductosDbContext db) : IProductoRepository
{
    public Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
        => db.Productos.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExisteNombreYMarcaAsync(string nombre, string marca, Guid? excluirId = null, CancellationToken ct = default)
    {
        // Coincide con el indice unico (Marca, lower(Nombre)) creado en la migracion inicial.
        var nombreNormalizado = nombre.ToLowerInvariant();
        return db.Productos.AnyAsync(p =>
                p.Marca == marca &&
                p.Nombre.ToLower() == nombreNormalizado &&
                (excluirId == null || p.Id != excluirId),
            ct);
    }

    public void Agregar(Producto producto) => db.Productos.Add(producto);
}
