using CrudProductos.Domain.Productos;

namespace CrudProductos.UnitTests.Domain;

public sealed class ProductoTests
{
    private static readonly DateTime Ahora = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

    private static Producto CrearValido() => Producto.Crear(
        Guid.NewGuid(), "  Arroz largo fino ", "  Bolsa 1 kg ", " tio pepe ", 12_500m, 10, UnidadMedida.Kilogramo, Ahora).Valor;

    [Fact]
    public void Crear_con_datos_validos_normaliza_y_queda_activo()
    {
        var producto = CrearValido();

        Assert.Equal("Arroz largo fino", producto.Nombre);
        Assert.Equal("Bolsa 1 kg", producto.Descripcion);
        Assert.Equal("TIO PEPE", producto.Marca);
        Assert.Equal(EstadoProducto.Activo, producto.Estado);
        Assert.Equal(Ahora, producto.FechaCreacion);
        Assert.Null(producto.FechaActualizacion);
    }

    [Theory]
    [InlineData("", "Marca", 100, 1, "Producto.NombreObligatorio")]
    [InlineData("Nombre", " ", 100, 1, "Producto.MarcaObligatoria")]
    [InlineData("Nombre", "Marca", 0, 1, "Producto.PrecioInvalido")]
    [InlineData("Nombre", "Marca", 10.555, 1, "Producto.PrecioInvalido")]
    [InlineData("Nombre", "Marca", 100, -1, "Producto.StockNegativo")]
    public void Crear_con_datos_invalidos_devuelve_error(string nombre, string marca, double precio, int stock, string codigo)
    {
        var resultado = Producto.Crear(Guid.NewGuid(), nombre, null, marca, (decimal)precio, stock, UnidadMedida.Unidad, Ahora);

        Assert.True(resultado.EsFallido);
        Assert.Equal(codigo, resultado.Error!.Codigo);
    }

    [Fact]
    public void Crear_con_unidad_no_definida_devuelve_error()
    {
        var resultado = Producto.Crear(Guid.NewGuid(), "N", null, "M", 100m, 1, (UnidadMedida)99, Ahora);

        Assert.Equal("Producto.UnidadMedidaInvalida", resultado.Error!.Codigo);
    }

    [Fact]
    public void ActualizarParcial_conserva_los_campos_no_enviados()
    {
        var producto = CrearValido();
        var despues = Ahora.AddHours(1);

        var resultado = producto.ActualizarParcial(null, null, null, 13_000m, null, null, despues);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(13_000m, producto.Precio);
        Assert.Equal("Arroz largo fino", producto.Nombre);
        Assert.Equal(10, producto.Stock);
        Assert.Equal(despues, producto.FechaActualizacion);
    }

    [Fact]
    public void Actualizar_un_producto_inactivo_devuelve_conflicto()
    {
        var producto = CrearValido();
        producto.Desactivar(Ahora);

        var resultado = producto.Actualizar("Otro", null, "Marca", 100m, 1, UnidadMedida.Unidad, Ahora);

        Assert.True(resultado.EsFallido);
        Assert.Equal(ProductoErrores.Inactivo, resultado.Error);
    }

    [Fact]
    public void Desactivar_y_activar_son_idempotentes()
    {
        var producto = CrearValido();

        Assert.True(producto.Desactivar(Ahora).EsExitoso);
        Assert.True(producto.Desactivar(Ahora).EsExitoso);
        Assert.Equal(EstadoProducto.Inactivo, producto.Estado);

        Assert.True(producto.Activar(Ahora).EsExitoso);
        Assert.True(producto.Activar(Ahora).EsExitoso);
        Assert.Equal(EstadoProducto.Activo, producto.Estado);
    }

    [Fact]
    public void Descripcion_vacia_se_guarda_como_null()
    {
        var producto = Producto.Crear(Guid.NewGuid(), "N", "   ", "M", 100m, 0, UnidadMedida.Caja, Ahora).Valor;

        Assert.Null(producto.Descripcion);
    }
}
