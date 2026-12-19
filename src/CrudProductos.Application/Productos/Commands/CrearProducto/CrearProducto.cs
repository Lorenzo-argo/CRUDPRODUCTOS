using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Productos.Commands.CrearProducto;

public sealed record CrearProductoCommand(
    string Nombre,
    string? Descripcion,
    string Marca,
    decimal Precio,
    int Stock,
    UnidadMedida UnidadMedida) : ICommand<Resultado<ProductoResponse>>;

internal sealed class CrearProductoCommandValidator : AbstractValidator<CrearProductoCommand>
{
    public CrearProductoCommandValidator(ProductoSettings settings)
    {
        RuleFor(x => x.Nombre).NombreProducto();
        RuleFor(x => x.Descripcion).DescripcionProducto();
        RuleFor(x => x.Marca).MarcaProducto();
        RuleFor(x => x.Precio).PrecioProducto(settings);
        RuleFor(x => x.Stock).StockProducto(settings);
        RuleFor(x => x.UnidadMedida).UnidadMedidaProducto();
    }
}

internal sealed class CrearProductoCommandHandler(
    IProductoRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CrearProductoCommandHandler> logger) : ICommandHandler<CrearProductoCommand, Resultado<ProductoResponse>>
{
    public async Task<Resultado<ProductoResponse>> Handle(CrearProductoCommand command, CancellationToken ct)
    {
        var nombre = Producto.NormalizarNombre(command.Nombre);
        var marca = Producto.NormalizarMarca(command.Marca);

        if (await repository.ExisteNombreYMarcaAsync(nombre, marca, ct: ct))
            return ProductoErrores.Duplicado(nombre, marca);

        var resultado = Producto.Crear(
            Guid.CreateVersion7(),
            command.Nombre,
            command.Descripcion,
            command.Marca,
            command.Precio,
            command.Stock,
            command.UnidadMedida,
            timeProvider.GetUtcNow().UtcDateTime);

        if (resultado.EsFallido)
            return resultado.Error;

        var producto = resultado.Valor;
        repository.Agregar(producto);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation(
            "Producto {ProductoId} creado: {Nombre} ({Marca}), precio {Precio}, stock {Stock} {UnidadMedida}",
            producto.Id, producto.Nombre, producto.Marca, producto.Precio, producto.Stock, producto.UnidadMedida);
        return producto.ToResponse();
    }
}
