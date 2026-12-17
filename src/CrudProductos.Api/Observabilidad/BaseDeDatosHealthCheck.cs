using CrudProductos.Infrastructure.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CrudProductos.Api.Observabilidad;

public sealed class BaseDeDatosHealthCheck(IVerificadorConexionDb verificador) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        => await verificador.EstaDisponibleAsync(cancellationToken)
            ? HealthCheckResult.Healthy("PostgreSQL disponible")
            : HealthCheckResult.Unhealthy("PostgreSQL no responde");
}
