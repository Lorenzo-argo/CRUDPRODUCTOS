namespace CrudProductos.Domain.Productos;

/// <summary>Estado del producto. Un producto Inactivo esta dado de baja logicamente.</summary>
public enum EstadoProducto
{
    Activo = 1,
    Inactivo = 2
}

/// <summary>Unidad en la que se mide el stock y se expresa el precio.</summary>
public enum UnidadMedida
{
    Unidad = 1,
    Kilogramo = 2,
    Gramo = 3,
    Litro = 4,
    Mililitro = 5,
    Metro = 6,
    Caja = 7,
    Paquete = 8
}
