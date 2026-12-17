using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace CrudProductos.Application.Productos.Commands.CambiarEstadoProducto;

/// <summary>Activa o inactiva un producto. Es idempotente.</summary>
public sealed record CambiarEstadoProductoCommand(Guid Id, EstadoProducto Estado) : ICommand<Resultado<ProductoResponse>>;

internal sealed class CambiarEstadoProductoCommandValidator : AbstractValidator<CambiarEstadoProductoCommand>
{
    public CambiarEstadoProductoCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El id del producto es obligatorio.");
        RuleFor(x => x.Estado)
            .IsInEnum()
            .WithMessage($"El estado es obligatorio. Valores permitidos: {string.Join(", ", Enum.GetNames<EstadoProducto>())}.");
    }
}

internal sealed class CambiarEstadoProductoCommandHandler(
    IProductoRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CambiarEstadoProductoCommandHandler> logger)
    : ICommandHandler<CambiarEstadoProductoCommand, Resultado<ProductoResponse>>
{
    public async Task<Resultado<ProductoResponse>> Handle(CambiarEstadoProductoCommand command, CancellationToken ct)
    {
        var producto = await repository.ObtenerPorIdAsync(command.Id, ct);
        if (producto is null)
            return ProductoErrores.NoEncontrado(command.Id);

        var ahora = timeProvider.GetUtcNow().UtcDateTime;
        var resultado = command.Estado == EstadoProducto.Activo
            ? producto.Activar(ahora)
            : producto.Desactivar(ahora);

        if (resultado.EsFallido)
            return resultado.Error;

        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Producto {ProductoId} cambiado a estado {Estado}", producto.Id, producto.Estado);
        return producto.ToResponse();
    }
}
