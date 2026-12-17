using CrudProductos.Application.Abstractions.Data;
using CrudProductos.Application.Abstractions.Messaging;
using CrudProductos.Domain.Common;
using CrudProductos.Domain.Productos;
using FluentValidation;

namespace CrudProductos.Application.Productos.Queries.ObtenerProductoPorId;

public sealed record ObtenerProductoPorIdQuery(Guid Id) : IQuery<Resultado<ProductoResponse>>;

internal sealed class ObtenerProductoPorIdQueryValidator : AbstractValidator<ObtenerProductoPorIdQuery>
{
    public ObtenerProductoPorIdQueryValidator()
        => RuleFor(x => x.Id).NotEmpty().WithMessage("El id del producto es obligatorio.");
}

internal sealed class ObtenerProductoPorIdQueryHandler(IProductosReadStore readStore)
    : IQueryHandler<ObtenerProductoPorIdQuery, Resultado<ProductoResponse>>
{
    public async Task<Resultado<ProductoResponse>> Handle(ObtenerProductoPorIdQuery query, CancellationToken ct)
    {
        var producto = await readStore.ObtenerPorIdAsync(query.Id, ct);
        return producto is null
            ? ProductoErrores.NoEncontrado(query.Id)
            : producto;
    }
}
