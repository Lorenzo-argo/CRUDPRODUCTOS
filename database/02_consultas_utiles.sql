-- Consultas de apoyo para revisar los datos desde psql o pgAdmin.

-- Productos activos ordenados por nombre
SELECT "Id", "Nombre", "Marca", "Precio", "Stock", "UnidadMedida", "Estado", "FechaCreacion", "FechaActualizacion"
FROM "Productos"
WHERE "Estado" = 'Activo'
ORDER BY "Nombre";

-- Productos dados de baja (baja logica)
SELECT "Id", "Nombre", "Marca", "FechaActualizacion"
FROM "Productos"
WHERE "Estado" = 'Inactivo';

-- Productos sin stock
SELECT "Id", "Nombre", "Marca", "UnidadMedida"
FROM "Productos"
WHERE "Stock" = 0 AND "Estado" = 'Activo';
