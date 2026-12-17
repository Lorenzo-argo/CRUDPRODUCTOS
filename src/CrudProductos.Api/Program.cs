using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using CrudProductos.Api;
using CrudProductos.Api.Endpoints;
using CrudProductos.Api.ExceptionHandling;
using CrudProductos.Api.Observabilidad;
using CrudProductos.Application;
using CrudProductos.Application.Productos;
using CrudProductos.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Serilog;

SerilogExtensions.ConfigurarBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.WebHost.ConfigureKestrel(o => o.AddServerHeader = false);
    builder.Host.AgregarObservabilidadSerilog();

    // ---------- JSON ----------
    builder.Services.Configure<JsonOptions>(o =>
    {
        o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        o.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Latin1Supplement);
        o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
    });

    // Los errores de binding (JSON mal formado, tipo incorrecto) llegan al GlobalExceptionHandler
    // en todos los ambientes, para responder siempre ProblemDetails y no un 400 vacio.
    builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);

    // ---------- Errores ----------
    builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
        ctx.ProblemDetails.Extensions.TryAdd("traceId", ctx.HttpContext.TraceIdentifier);
        ctx.ProblemDetails.Extensions.TryAdd("correlationId", SerilogExtensions.ObtenerCorrelationId(ctx.HttpContext));
    });
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // ---------- Versionado + OpenAPI/Swagger ----------
    builder.Services.AddVersionadoYDocumentacion();

    // ---------- Capas ----------
    builder.Services.AddOptions<ProductoSettings>()
        .Bind(builder.Configuration.GetSection(ProductoSettings.SectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<ProductoSettings>>().Value);

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Falta la connection string 'DefaultConnection'. Configurala con User Secrets desde la carpeta src/CrudProductos.Api: " +
            "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"Host=localhost;Port=5432;Database=CrudProductosDb;Username=postgres;Password=TU_PASSWORD\"");
    }

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(connectionString);

    builder.Services.AddHealthChecks()
        .AddCheck<BaseDeDatosHealthCheck>("postgresql", tags: ["ready"]);

    var app = builder.Build();

    await app.Services.InicializarBaseDeDatosAsync(
        aplicarMigraciones: app.Configuration.GetValue("BaseDeDatos:AplicarMigracionesAlIniciar", false),
        cargarDatosDeEjemplo: app.Configuration.GetValue("BaseDeDatos:CargarDatosDeEjemplo", false));

    // ---------- Pipeline ----------
    app.UsarCorrelacionYLoggingHttp();
    app.UseExceptionHandler();
    app.UseStatusCodePages(); // 404 de ruta inexistente, 405, etc. tambien como ProblemDetails

    if (app.Configuration.GetValue("OpenApi:Habilitado", app.Environment.IsDevelopment()))
    {
        app.UsarDocumentacionApi();
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
    }

    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });

    app.MapProductosEndpoints();

    await app.RunAsync();
    return 0;
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "La aplicacion termino de forma inesperada");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}

/// <summary>Expuesto para pruebas de integracion con WebApplicationFactory.</summary>
public partial class Program;
