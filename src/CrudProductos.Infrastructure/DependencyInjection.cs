using CrudProductos.Application.Abstractions.Data;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using CrudProductos.Infrastructure.Health;
using CrudProductos.Infrastructure.Persistence;
using CrudProductos.Infrastructure.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        // Reintentos ante fallos transitorios de red o de arranque de PostgreSQL.
        services.AddDbContext<ProductosDbContext>(options => options
            .UseNpgsql(connectionString, npgsql =>
                npgsql.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null))
            // Un error = un log. EF registraria como Error cada comando o conexion fallida aunque la
            // excepcion se maneje despues (primera consulta al historial de migraciones, cada reintento
            // ante una caida de PostgreSQL...). Esos eventos bajan a Debug: el GlobalExceptionHandler
            // (o el arranque) registra el error real una sola vez, con su nivel y el traceId.
            // Cada reintento automatico si queda visible, como Warning.
            .ConfigureWarnings(w => w.Log(
                (RelationalEventId.CommandError, LogLevel.Debug),
                (RelationalEventId.ConnectionError, LogLevel.Debug),
                (CoreEventId.QueryIterationFailed, LogLevel.Debug),
                (CoreEventId.SaveChangesFailed, LogLevel.Debug),
                (CoreEventId.ExecutionStrategyRetrying, LogLevel.Warning))));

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
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("CrudProductos.Infrastructure.InicializacionBaseDeDatos");

        if (aplicarMigraciones)
        {
            var pendientes = (await db.Database.GetPendingMigrationsAsync(ct)).ToArray();
            if (pendientes.Length == 0)
            {
                logger.LogInformation("Base de datos al dia: no hay migraciones pendientes");
            }
            else
            {
                logger.LogInformation("Aplicando {Cantidad} migraciones pendientes: {Migraciones}", pendientes.Length, pendientes);
                // EF Core 9+ toma un lock en la base: si varias replicas arrancan a la vez, esperan su turno.
                await db.Database.MigrateAsync(ct);
                logger.LogInformation("Migraciones aplicadas correctamente");
            }
        }

        if (cargarDatosDeEjemplo)
        {
            var insertados = await DatosDeEjemplo.CargarAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>(), ct);
            if (insertados > 0)
                logger.LogInformation("Datos de ejemplo cargados: {Cantidad} productos", insertados);
            else
                logger.LogInformation("Datos de ejemplo omitidos: la tabla ya tiene productos");
        }
    }
}
