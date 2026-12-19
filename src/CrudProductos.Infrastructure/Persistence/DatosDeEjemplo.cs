using CrudProductos.Domain.Productos;
using Microsoft.EntityFrameworkCore;


namespace CrudProductos.Infrastructure.Persistence;

/// <summary>
/// Datos de ejemplo para desarrollo local. Solo se cargan si la tabla esta vacia.
/// Es seguro con varias replicas: un advisory lock de PostgreSQL hace que solo una instancia
/// compruebe e inserte a la vez; las demas ven la tabla con datos y no hacen nada.
/// </summary>
internal static class DatosDeEjemplo
{
    private const long ClaveLockDatosDeEjemplo = 7_310_482_901;

    public static Task<int> CargarAsync(ProductosDbContext db, TimeProvider timeProvider, CancellationToken ct)
    {
        // Con EnableRetryOnFailure, las transacciones explicitas deben ir dentro de la estrategia de ejecucion.
        var estrategia = db.Database.CreateExecutionStrategy();
        return estrategia.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ClaveLockDatosDeEjemplo})", ct);

            var insertados = await InsertarSiEstaVaciaAsync(db, timeProvider, ct);
            await transaccion.CommitAsync(ct);
            return insertados;
        });
    }

    private static async Task<int> InsertarSiEstaVaciaAsync(ProductosDbContext db, TimeProvider timeProvider, CancellationToken ct)
    {
        if (await db.Productos.AnyAsync(ct))
            return 0;

        var ahora = timeProvider.GetUtcNow().UtcDateTime;

        (string Nombre, string Descripcion, string Marca, decimal Precio, int Stock, UnidadMedida Unidad)[] datos =
        [
            ("Arroz largo fino", "Arroz tipo 1, bolsa de 1 kg", "Tio Pepe", 12_500m, 120, UnidadMedida.Kilogramo),
            ("Aceite de girasol", "Botella de 900 ml", "Natura", 18_900m, 60, UnidadMedida.Litro),
            ("Yerba mate compuesta", "Paquete de 500 g con hierbas", "Selecta", 22_000m, 80, UnidadMedida.Paquete),
            ("Cable UTP Cat6", "Cable de red para interiores, venta por metro", "Furukawa", 4_500m, 500, UnidadMedida.Metro),
            ("Agua mineral sin gas", "Caja de 6 botellas de 2 L", "Pureza", 35_000m, 40, UnidadMedida.Caja),
            ("Monitor 24 pulgadas", "Monitor IPS Full HD", "Samsung", 1_250_000m, 8, UnidadMedida.Unidad)
        ];

        var productos = datos.Select((d, i) => Producto.Crear(
                Guid.CreateVersion7(), d.Nombre, d.Descripcion, d.Marca, d.Precio, d.Stock, d.Unidad,
                ahora.AddDays(-(datos.Length - i)))
            .Valor);

        db.Productos.AddRange(productos);
        await db.SaveChangesAsync(ct);
        return datos.Length;
    }
}
