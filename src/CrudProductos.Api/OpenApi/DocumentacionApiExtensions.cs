using Asp.Versioning;

namespace CrudProductos.Api;

/// <summary>Versiones publicadas de la API. Agregar aqui una nueva version antes de mapear sus endpoints.</summary>
public static class ApiVersiones
{
    public static readonly ApiVersion V1 = new(1, 0);
}

public static class DocumentacionApiExtensions
{
    /// <summary>
    /// Versionado por segmento de URL (/api/v1/...) + un documento OpenAPI por version.
    /// Las respuestas incluyen el header api-supported-versions.
    /// </summary>
    public static IServiceCollection AddVersionadoYDocumentacion(this IServiceCollection services)
    {
        services
            .AddApiVersioning(options =>
            {
                options.DefaultApiVersion = ApiVersiones.V1;
                options.AssumeDefaultVersionWhenUnspecified = false;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            })
            .AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";      // v1, v2...
                options.SubstituteApiVersionInUrl = true; // /api/v1/productos en vez de /api/v{version}/productos
            })
            .AddOpenApi();

        return services;
    }

    /// <summary>Expone /openapi/v1.json y la interfaz Swagger UI en /swagger.</summary>
    public static WebApplication UsarDocumentacionApi(this WebApplication app)
    {
        app.MapOpenApi().WithDocumentPerVersion();

        app.UseSwaggerUI(options =>
        {
            options.DocumentTitle = "CRUDPRODUCTOS API";
            options.RoutePrefix = "swagger";

            // La version mas nueva aparece primero en el selector.
            foreach (var descripcion in app.DescribeApiVersions().Reverse())
            {
                options.SwaggerEndpoint(
                    $"/openapi/{descripcion.GroupName}.json",
                    descripcion.GroupName.ToUpperInvariant());
            }

            options.DisplayRequestDuration();
            options.EnableTryItOutByDefault();
        });

        return app;
    }
}
