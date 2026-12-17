using CrudProductos.Application.Abstractions.Data;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using CrudProductos.Infrastructure.Health;
using CrudProductos.Infrastructure.Persistence;
using CrudProductos.Infrastructure.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CrudProductos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        // Reintentos ante fallos transitorios de red o de arranque de PostgreSQL.
        services.AddDbContext<ProductosDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null)));

        // Escritura
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ProductosDbContext>());
        services.AddScoped<IProductoRepository, ProductoRepository>();

        // Lectura
        services.AddScoped<IProductosReadStore, ProductosReadStore>();

        services.AddScoped<IVerificadorConexionDb, VerificadorConexionDb>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    /// <summary>
    /// Aplica las migraciones pendientes y, si se pide, carga datos de ejemplo.
    /// Pensado para desarrollo local; en otros ambientes se controla por configuracion.
    /// </summary>
    public static async Task InicializarBaseDeDatosAsync(
        this IServiceProvider serviceProvider,
        bool aplicarMigraciones,
        bool cargarDatosDeEjemplo,
        CancellationToken ct = default)
    {
        if (!aplicarMigraciones && !cargarDatosDeEjemplo)
            return;

        await using var scope = serviceProvider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ProductosDbContext>();

        if (aplicarMigraciones)
            await db.Database.MigrateAsync(ct);

        if (cargarDatosDeEjemplo)
            await DatosDeEjemplo.CargarAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>(), ct);
    }
}
