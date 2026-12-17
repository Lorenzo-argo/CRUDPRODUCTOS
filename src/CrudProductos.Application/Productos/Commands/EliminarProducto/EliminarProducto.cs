using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Productos.Commands.EliminarProducto;

/// <summary>
/// Baja logica: el producto pasa a Inactivo y conserva su historial.
/// Es idempotente: eliminar un producto ya inactivo tambien responde exito.
/// </summary>
public sealed record EliminarProductoCommand(Guid Id) : ICommand<Resultado>;

internal sealed class EliminarProductoCommandValidator : AbstractValidator<EliminarProductoCommand>
{
    public EliminarProductoCommandValidator()
        => RuleFor(x => x.Id).NotEmpty().WithMessage("El id del producto es obligatorio.");
}

internal sealed class EliminarProductoCommandHandler(
    IProductoRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<EliminarProductoCommandHandler> logger) : ICommandHandler<EliminarProductoCommand, Resultado>
{
    public async Task<Resultado> Handle(EliminarProductoCommand command, CancellationToken ct)
    {
        var producto = await repository.ObtenerPorIdAsync(command.Id, ct);
        if (producto is null)
            return ProductoErrores.NoEncontrado(command.Id);

        var resultado = producto.Desactivar(timeProvider.GetUtcNow().UtcDateTime);
        if (resultado.EsFallido)
            return resultado;

        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto {ProductoId} dado de baja (logica)", producto.Id);
        return Resultado.Exito();
    }
}
