using CrudProductos.Application.Productos;
using CrudProductos.Application.Productos.Commands.CrearProducto;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using Microsoft.Extensions.Logging.Abstractions;

namespace CrudProductos.UnitTests.Application;

public sealed class CrearProductoTests
{
    private static readonly ProductoSettings Settings = new() { PrecioMinimo = 1_000m, PrecioMaximo = 50_000_000m, StockMaximo = 1_000 };

    private static CrearProductoCommand ComandoValido() =>
        new("Arroz largo fino", "Bolsa 1 kg", "Tio Pepe", 12_500m, 10, UnidadMedida.Kilogramo);

    [Fact]
    public void Validador_acepta_un_comando_valido()
    {
        var resultado = new CrearProductoCommandValidator(Settings).Validate(ComandoValido());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Validador_rechaza_precio_fuera_de_rango_stock_excedido_y_unidad_faltante()
    {
        var comando = ComandoValido() with { Precio = 500m, Stock = 5_000, UnidadMedida = default };

        var resultado = new CrearProductoCommandValidator(Settings).Validate(comando);

        var campos = resultado.Errors.Select(e => e.PropertyName).ToHashSet();
        Assert.Contains(nameof(CrearProductoCommand.Precio), campos);
        Assert.Contains(nameof(CrearProductoCommand.Stock), campos);
        Assert.Contains(nameof(CrearProductoCommand.UnidadMedida), campos);
    }

    [Fact]
    public async Task Handler_crea_el_producto_y_guarda()
    {
        var repo = new RepositorioFalso();
        var uow = new UnidadDeTrabajoFalsa();
        var handler = new CrearProductoCommandHandler(repo, uow, new RelojFijo(), NullLogger<CrearProductoCommandHandler>.Instance);

        var resultado = await handler.Handle(ComandoValido(), CancellationToken.None);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("TIO PEPE", resultado.Valor.Marca);
        Assert.Equal(EstadoProducto.Activo, resultado.Valor.Estado);
        Assert.Single(repo.Agregados);
        Assert.Equal(1, uow.Guardados);
    }

    [Fact]
    public async Task Handler_devuelve_conflicto_si_ya_existe_nombre_y_marca()
    {
        var repo = new RepositorioFalso { ExisteDuplicado = true };
        var uow = new UnidadDeTrabajoFalsa();
        var handler = new CrearProductoCommandHandler(repo, uow, new RelojFijo(), NullLogger<CrearProductoCommandHandler>.Instance);

        var resultado = await handler.Handle(ComandoValido(), CancellationToken.None);

        Assert.True(resultado.EsFallido);
        Assert.Equal(TipoError.Conflicto, resultado.Error!.Tipo);
        Assert.Empty(repo.Agregados);
        Assert.Equal(0, uow.Guardados);
    }

    private sealed class RepositorioFalso : IProductoRepository
    {
        public bool ExisteDuplicado { get; init; }
        public List<Producto> Agregados { get; } = [];

        public Task<Producto?> ObtenerPorIdAsync(Guid id, CancellationToken ct = default)
            => Task.FromResult(Agregados.FirstOrDefault(p => p.Id == id));

        public Task<bool> ExisteNombreYMarcaAsync(string nombre, string marca, Guid? excluirId = null, CancellationToken ct = default)
            => Task.FromResult(ExisteDuplicado);

        public void Agregar(Producto producto) => Agregados.Add(producto);
    }

    private sealed class UnidadDeTrabajoFalsa : IUnitOfWork
    {
        public int Guardados { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            Guardados++;
            return Task.FromResult(1);
        }
    }

    private sealed class RelojFijo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    }
}
