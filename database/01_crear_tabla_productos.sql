-- ============================================================================
-- 01_crear_tabla_productos.sql (PostgreSQL)
-- Alternativa MANUAL a las migraciones de EF Core: crea el mismo esquema que la
-- migracion 20261217000000_CrearTablaProductos y la registra en __EFMigrationsHistory,
-- asi la API no intenta recrearla al iniciar.
-- Si usas las migraciones automaticas (modo Development) NO necesitas este script.
-- ============================================================================

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId"    VARCHAR(150) NOT NULL,
    "ProductVersion" VARCHAR(32)  NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

CREATE TABLE IF NOT EXISTS "Productos" (
    "Id"                 UUID                     NOT NULL,
    "Nombre"             VARCHAR(150)             NOT NULL,
    "Descripcion"        VARCHAR(1000)            NULL,
    "Marca"              VARCHAR(100)             NOT NULL,
    "Precio"             NUMERIC(18, 2)           NOT NULL,
    "Stock"              INTEGER                  NOT NULL,
    "UnidadMedida"       VARCHAR(20)              NOT NULL,
    "Estado"             VARCHAR(20)              NOT NULL,
    "FechaCreacion"      TIMESTAMP WITH TIME ZONE NOT NULL,
    "FechaActualizacion" TIMESTAMP WITH TIME ZONE NULL,

    CONSTRAINT "PK_Productos" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_Productos_Estado"       CHECK ("Estado" IN ('Activo', 'Inactivo')),
    CONSTRAINT "CK_Productos_Precio"       CHECK ("Precio" > 0),
    CONSTRAINT "CK_Productos_Stock"        CHECK ("Stock" >= 0),
    CONSTRAINT "CK_Productos_UnidadMedida" CHECK ("UnidadMedida" IN ('Unidad', 'Kilogramo', 'Gramo', 'Litro', 'Mililitro', 'Metro', 'Caja', 'Paquete'))
);

CREATE INDEX IF NOT EXISTS "IX_Productos_Estado" ON "Productos" ("Estado");

-- Nombre unico por marca, sin distinguir mayusculas/minusculas
CREATE UNIQUE INDEX IF NOT EXISTS "UX_Productos_Marca_Nombre" ON "Productos" ("Marca", lower("Nombre"));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261217000000_CrearTablaProductos', '10.0.10')
ON CONFLICT ("MigrationId") DO NOTHING;
