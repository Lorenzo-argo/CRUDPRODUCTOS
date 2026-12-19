using System.Reflection;
using System.Text.RegularExpressions;
using Serilog;
using Serilog.Context;
using Serilog.Events;

namespace CrudProductos.Api.Observabilidad;

public static partial class SerilogExtensions
{
    public const string CorrelationHeader = "X-Correlation-Id";
    private const string CorrelationItemKey = "CorrelationId";

    public static void ConfigurarBootstrapLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateBootstrapLogger();
    }

    public static IHostBuilder AgregarObservabilidadSerilog(this IHostBuilder host)
    {
        // Version semantica (la que define Directory.Build.props o el tag git en el pipeline), sin el hash del commit.
        var version = (Assembly.GetEntryAssembly()?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0")
            .Split('+')[0];

        return host.UseSerilog((context, services, loggerConfig) =>
        {
            loggerConfig
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithProperty("Servicio", "CrudProductos.Api")
                .Enrich.WithProperty("Version", version)
                .WriteTo.Async(a => a.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"));

            var seqUrl = context.Configuration["Seq:Url"];
            if (!string.IsNullOrWhiteSpace(seqUrl))
            {
                var seqApiKey = context.Configuration["Seq:ApiKey"];
                loggerConfig.WriteTo.Async(a => a.Seq(
                    serverUrl: seqUrl,
                    apiKey: string.IsNullOrWhiteSpace(seqApiKey) ? null : seqApiKey));
            }
        });
    }

    /// <summary>
    /// Propaga X-Correlation-Id (o genera uno) y registra cada peticion HTTP en una sola linea.
    /// El valor recibido se valida para evitar inyeccion en logs y headers.
    /// </summary>
    public static WebApplication UsarCorrelacionYLoggingHttp(this WebApplication app)
    {
        app.Use(async (httpContext, next) =>
        {
            var recibido = httpContext.Request.Headers[CorrelationHeader].FirstOrDefault();
            var correlationId = !string.IsNullOrEmpty(recibido) && CorrelationIdValido().IsMatch(recibido)
                ? recibido
                : httpContext.TraceIdentifier;

            httpContext.Items[CorrelationItemKey] = correlationId;
            httpContext.Response.Headers[CorrelationHeader] = correlationId;

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                await next();
            }
        });

        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} respondio {StatusCode} en {Elapsed:0.0} ms";

            // Information = peticion correcta, Warning = error del cliente (4xx),
            // Error = fallo del servidor (5xx). Las sondas de Kubernetes (/health) llegan cada pocos
            // segundos: Debug si responden bien y Warning si fallan (el detalle lo registra el health check).
            options.GetLevel = (httpContext, _, ex) =>
            {
                var status = httpContext.Response.StatusCode;
                if (httpContext.Request.Path.StartsWithSegments("/health"))
                    return status >= 500 ? LogEventLevel.Warning : LogEventLevel.Debug;
                if (ex is not null || status >= 500)
                    return LogEventLevel.Error;
                if (status >= 400)
                    return LogEventLevel.Warning;
                return LogEventLevel.Information;
            };

            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                diagnosticContext.Set("TraceId", httpContext.TraceIdentifier);
                diagnosticContext.Set("ClientIp", httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida");
                diagnosticContext.Set("Endpoint", httpContext.GetEndpoint()?.DisplayName ?? "sin-endpoint");
            };
        });

        return app;
    }

    public static string ObtenerCorrelationId(HttpContext context)
        => context.Items[CorrelationItemKey] as string ?? context.TraceIdentifier;

    [GeneratedRegex("^[A-Za-z0-9._:-]{1,64}$")]
    private static partial Regex CorrelationIdValido();
}
