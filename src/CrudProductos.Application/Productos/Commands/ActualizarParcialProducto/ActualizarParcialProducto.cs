using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Productos.Commands.ActualizarParcialProducto;

/// <summary>Actualizacion parcial (PATCH): solo se modifican los campos enviados (no null).</summary>
public sealed record ActualizarParcialProductoCommand(
    Guid Id,
    string? Nombre,
    string? Descripcion,
    string? Marca,
    decimal? Precio,
    int? Stock,
    UnidadMedida? UnidadMedida) : ICommand<Resultado<ProductoResponse>>
{
    public bool TieneCambios =>
        Nombre is not null || Descripcion is not null || Marca is not null ||
        Precio is not null || Stock is not null || UnidadMedida is not null;
}

internal sealed class ActualizarParcialProductoCommandValidator : AbstractValidator<ActualizarParcialProductoCommand>
{
    public ActualizarParcialProductoCommandValidator(ProductoSettings settings)
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El id del producto es obligatorio.");

        RuleFor(x => x)
            .Must(x => x.TieneCambios)
            .OverridePropertyName("body")
            .WithMessage("Debe enviar al menos un campo para actualizar.");

        When(x => x.Nombre is not null, () => RuleFor(x => x.Nombre!).NombreProducto());
        When(x => x.Descripcion is not null, () => RuleFor(x => x.Descripcion).DescripcionProducto());
        When(x => x.Marca is not null, () => RuleFor(x => x.Marca!).MarcaProducto());
        When(x => x.Precio is not null, () => RuleFor(x => x.Precio!.Value).PrecioProducto(settings).OverridePropertyName(nameof(ActualizarParcialProductoCommand.Precio)));
        When(x => x.Stock is not null, () => RuleFor(x => x.Stock!.Value).StockProducto(settings).OverridePropertyName(nameof(ActualizarParcialProductoCommand.Stock)));
        When(x => x.UnidadMedida is not null, () => RuleFor(x => x.UnidadMedida!.Value).UnidadMedidaProducto().OverridePropertyName(nameof(ActualizarParcialProductoCommand.UnidadMedida)));
    }
}

internal sealed class ActualizarParcialProductoCommandHandler(
    IProductoRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ActualizarParcialProductoCommandHandler> logger)
    : ICommandHandler<ActualizarParcialProductoCommand, Resultado<ProductoResponse>>
{
    public async Task<Resultado<ProductoResponse>> Handle(ActualizarParcialProductoCommand command, CancellationToken ct)
    {
        var producto = await repository.ObtenerPorIdAsync(command.Id, ct);
        if (producto is null)
            return ProductoErrores.NoEncontrado(command.Id);

        if (command.Nombre is not null || command.Marca is not null)
        {
            var nombre = Producto.NormalizarNombre(command.Nombre ?? producto.Nombre);
            var marca = Producto.NormalizarMarca(command.Marca ?? producto.Marca);
            if (await repository.ExisteNombreYMarcaAsync(nombre, marca, excluirId: producto.Id, ct))
                return ProductoErrores.Duplicado(nombre, marca);
        }

        var resultado = producto.ActualizarParcial(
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

        logger.LogInformation("Producto {ProductoId} actualizado parcialmente", producto.Id);
        return producto.ToResponse();
    }
}
