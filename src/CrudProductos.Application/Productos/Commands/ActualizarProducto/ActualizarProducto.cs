using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Productos.Commands.ActualizarProducto;

/// <summary>Reemplazo completo de un producto (PUT).</summary>
public sealed record ActualizarProductoCommand(
    Guid Id,
    string Nombre,
    string? Descripcion,
    string Marca,
    decimal Precio,
    int Stock,
    UnidadMedida UnidadMedida) : ICommand<Resultado<ProductoResponse>>;

internal sealed class ActualizarProductoCommandValidator : AbstractValidator<ActualizarProductoCommand>
{
    public ActualizarProductoCommandValidator(ProductoSettings settings)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El id del producto es obligatorio.");
        RuleFor(x => x.Nombre).NombreProducto();
        RuleFor(x => x.Descripcion).DescripcionProducto();
        RuleFor(x => x.Marca).MarcaProducto();
        RuleFor(x => x.Precio).PrecioProducto(settings);
        RuleFor(x => x.Stock).StockProducto(settings);
        RuleFor(x => x.UnidadMedida).UnidadMedidaProducto();
    }
}

internal sealed class ActualizarProductoCommandHandler(
    IProductoRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ActualizarProductoCommandHandler> logger)
    : ICommandHandler<ActualizarProductoCommand, Resultado<ProductoResponse>>
{
    public async Task<Resultado<ProductoResponse>> Handle(ActualizarProductoCommand command, CancellationToken ct)
    {
        var producto = await repository.ObtenerPorIdAsync(command.Id, ct);
        if (producto is null)
            return ProductoErrores.NoEncontrado(command.Id);

        var nombre = Producto.NormalizarNombre(command.Nombre);
        var marca = Producto.NormalizarMarca(command.Marca);
        if (await repository.ExisteNombreYMarcaAsync(nombre, marca, excluirId: producto.Id, ct))
            return ProductoErrores.Duplicado(nombre, marca);

        var resultado = producto.Actualizar(
            command.Nombre,
            command.Descripcion,
            command.Marca,
            command.Precio,
            command.Stock,
            command.UnidadMedida,
            timeProvider.GetUtcNow().UtcDateTime);

        if (resultado.EsFallido)
            return resultado.Error;

        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto {ProductoId} reemplazado", producto.Id);
        return producto.ToResponse();
    }
}
