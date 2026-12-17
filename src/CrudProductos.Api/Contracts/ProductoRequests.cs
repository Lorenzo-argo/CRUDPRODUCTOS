using CrudProductos.Domain.Productos;

namespace CrudProductos.Api.Contracts;

// Contratos HTTP de entrada. Son independientes de los commands para que la API pueda
// evolucionar (v2, renombres) sin tocar los casos de uso. Id, Estado y fechas NO se
// reciben: los asigna el servidor.

/// <summary>Datos para crear un producto.</summary>
public sealed record CrearProductoRequest
{
    /// <summary>Nombre comercial. Unico por marca (sin distinguir mayusculas). Maximo 150 caracteres.</summary>
    /// <example>Arroz largo fino</example>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>Descripcion opcional. Maximo 1000 caracteres.</summary>
    /// <example>Arroz tipo 1, bolsa de 1 kg</example>
    public string? Descripcion { get; init; }

    /// <summary>Marca. Se guarda en mayusculas. Maximo 100 caracteres.</summary>
    /// <example>Tio Pepe</example>
    public string Marca { get; init; } = string.Empty;

    /// <summary>Precio por unidad de medida, con hasta 2 decimales. El rango permitido se configura en ProductoSettings.</summary>
    /// <example>12500</example>
    public decimal Precio { get; init; }

    /// <summary>Cantidad disponible, expresada en la unidad de medida. No puede ser negativa.</summary>
    /// <example>120</example>
    public int Stock { get; init; }

    /// <summary>Unidad de medida del stock.</summary>
    /// <example>Kilogramo</example>
    public UnidadMedida UnidadMedida { get; init; }
}

/// <summary>Reemplazo completo de los datos editables de un producto (PUT). Todos los campos son obligatorios.</summary>
public sealed record ActualizarProductoRequest
{
    /// <summary>Nombre comercial. Unico por marca. Maximo 150 caracteres.</summary>
    /// <example>Arroz largo fino premium</example>
    public string Nombre { get; init; } = string.Empty;

    /// <summary>Descripcion. Enviar null o vacio la elimina. Maximo 1000 caracteres.</summary>
    /// <example>Arroz tipo 1, bolsa de 1 kg</example>
    public string? Descripcion { get; init; }

    /// <summary>Marca. Maximo 100 caracteres.</summary>
    /// <example>Tio Pepe</example>
    public string Marca { get; init; } = string.Empty;

    /// <summary>Precio por unidad de medida, con hasta 2 decimales.</summary>
    /// <example>13900</example>
    public decimal Precio { get; init; }

    /// <summary>Cantidad disponible. No puede ser negativa.</summary>
    /// <example>100</example>
    public int Stock { get; init; }

    /// <summary>Unidad de medida del stock.</summary>
    /// <example>Kilogramo</example>
    public UnidadMedida UnidadMedida { get; init; }
}

/// <summary>Actualizacion parcial (PATCH). Solo se modifican los campos enviados; los omitidos conservan su valor.</summary>
public sealed record ActualizarParcialProductoRequest
{
    /// <summary>Nuevo nombre.</summary>
    public string? Nombre { get; init; }

    /// <summary>Nueva descripcion. Enviar "" la elimina.</summary>
    public string? Descripcion { get; init; }

    /// <summary>Nueva marca.</summary>
    public string? Marca { get; init; }

    /// <summary>Nuevo precio.</summary>
    /// <example>13500</example>
    public decimal? Precio { get; init; }

    /// <summary>Nuevo stock.</summary>
    /// <example>95</example>
    public int? Stock { get; init; }

    /// <summary>Nueva unidad de medida.</summary>
    public UnidadMedida? UnidadMedida { get; init; }
}

/// <summary>Cambio de estado de un producto.</summary>
public sealed record CambiarEstadoProductoRequest
{
    /// <summary>Estado destino: Activo o Inactivo.</summary>
    /// <example>Activo</example>
    public EstadoProducto Estado { get; init; }
}
