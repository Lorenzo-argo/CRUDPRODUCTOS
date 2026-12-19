using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Application.Behaviors;
using CrudProductos.Domain.Common;
using Microsoft.Extensions.Logging;

namespace CrudProductos.UnitTests.Application;

/// <summary>Verifica que cada situacion se registre con el nivel de log correcto.</summary>
public sealed class LoggingBehaviorTests
{
    private sealed record ConsultaDePrueba : IQuery<Resultado>;

    [Fact]
    public async Task Caso_de_uso_exitoso_se_registra_en_Debug()
    {
        var logger = new LoggerDePrueba<LoggingBehavior<ConsultaDePrueba, Resultado>>();
        var behavior = new LoggingBehavior<ConsultaDePrueba, Resultado>(logger);

        await behavior.Handle(new ConsultaDePrueba(), () => Task.FromResult(Resultado.Exito()), CancellationToken.None);

        var entrada = Assert.Single(logger.Entradas);
        Assert.Equal(LogLevel.Debug, entrada.Nivel);
    }

    [Fact]
    public async Task Error_de_negocio_se_registra_en_Warning_con_su_codigo()
    {
        var logger = new LoggerDePrueba<LoggingBehavior<ConsultaDePrueba, Resultado>>();
        var behavior = new LoggingBehavior<ConsultaDePrueba, Resultado>(logger);
        var error = Error.NoEncontrado("Producto.NoEncontrado", "No existe");

        await behavior.Handle(new ConsultaDePrueba(), () => Task.FromResult(Resultado.Fallo(error)), CancellationToken.None);

        var entrada = Assert.Single(logger.Entradas);
        Assert.Equal(LogLevel.Warning, entrada.Nivel);
        Assert.Contains("Producto.NoEncontrado", entrada.Mensaje);
    }

    private sealed class LoggerDePrueba<T> : ILogger<T>
    {
        public List<(LogLevel Nivel, string Mensaje)> Entradas { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Entradas.Add((logLevel, formatter(state, exception)));
    }
}
