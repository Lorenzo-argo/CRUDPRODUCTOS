# CRUDPRODUCTOS

API REST para el CRUD de productos, construida con **.NET 10**, **Minimal APIs**, **Clean Architecture**, **CQRS** (mediador propio `ISender`), **EF Core + PostgreSQL**, **FluentValidation**, **versionado de API**, **OpenAPI + Swagger UI** y **Serilog**.

Toma como base el proyecto ABMPRODUCTOS (mismos estándares de capas, mediador, behaviors, Serilog y PostgreSQL) y lo mejora en rutas, versionado, documentación, manejo de errores y separación de responsabilidades.

---

## 1. Ejecutar en local (Visual Studio o consola)

### Requisitos
* [.NET 10 SDK](https://dotnet.microsoft.com/download) (Visual Studio 2026 ya lo incluye)
* PostgreSQL 14 o superior instalado localmente, **o** Docker Desktop (ver paso opcional)

### Paso 1 — Base de datos
Crea una base vacía llamada `CrudProductosDb` (con pgAdmin o `psql`):

```sql
CREATE DATABASE "CrudProductosDb";
```

> **Opcional con Docker:** copia `.env.example` a `.env`, define `POSTGRES_PASSWORD` y ejecuta `docker compose up -d`. La base se crea sola.

### Paso 2 — Connection string (sin guardar contraseñas en el repositorio)
Desde la carpeta `src/CrudProductos.Api`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=CrudProductosDb;Username=postgres;Password=TU_PASSWORD"
```

En Visual Studio también puedes hacerlo con clic derecho sobre **CrudProductos.Api → Administrar secretos de usuario** y pegar:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=CrudProductosDb;Username=postgres;Password=TU_PASSWORD"
  }
}
```

### Paso 3 — Ejecutar
* **Visual Studio:** abre `CRUDPRODUCTOS.sln`, deja **CrudProductos.Api** como proyecto de inicio y presiona F5.
* **Consola:**
  ```powershell
  dotnet run --project src/CrudProductos.Api
  ```

En modo Development la API:
1. Aplica la migración y crea la tabla `Productos` automáticamente.
2. Carga 6 productos de ejemplo si la tabla está vacía.
3. Abre **Swagger UI** en `http://localhost:5110/swagger`.

> Si prefieres crear la tabla a mano, ejecuta `database/01_crear_tabla_productos.sql` (es equivalente a la migración y la registra en `__EFMigrationsHistory`).

### Pruebas
```powershell
dotnet test
```

---

## 2. Tabla `Productos`

| Columna | Tipo | Regla |
|---|---|---|
| `Id` | `uuid` | PK, generado por la API (UUID v7, ordenable por fecha) |
| `Nombre` | `varchar(150)` | Obligatorio. Único por marca sin distinguir mayúsculas |
| `Descripcion` | `varchar(1000)` | Opcional |
| `Marca` | `varchar(100)` | Obligatoria. Se guarda en mayúsculas |
| `Precio` | `numeric(18,2)` | > 0, máx. 2 decimales, rango configurable en `ProductoSettings` |
| `Stock` | `integer` | >= 0 |
| `UnidadMedida` | `varchar(20)` | `Unidad`, `Kilogramo`, `Gramo`, `Litro`, `Mililitro`, `Metro`, `Caja`, `Paquete` |
| `Estado` | `varchar(20)` | `Activo` / `Inactivo` (baja lógica) |
| `FechaCreacion` | `timestamptz` | UTC, la asigna el servidor |
| `FechaActualizacion` | `timestamptz` | UTC, null hasta la primera modificación |

Las reglas se aplican en tres niveles: validación de entrada (FluentValidation), dominio (entidad `Producto`) y base de datos (CHECK constraints e índice único).

---

## 3. Endpoints (v1)

Base: `/api/v1/productos`

| Método | Ruta | Acción | Éxito | Errores |
|---|---|---|---|---|
| `GET` | `/api/v1/productos` | Listar con filtros, orden y paginación | 200 | 400 |
| `GET` | `/api/v1/productos/{id}` | Obtener por id | 200 | 404 |
| `POST` | `/api/v1/productos` | Crear | 201 + `Location` | 400, 409, 415 |
| `PUT` | `/api/v1/productos/{id}` | Reemplazar todos los datos editables | 200 | 400, 404, 409, 415 |
| `PATCH` | `/api/v1/productos/{id}` | Actualizar solo los campos enviados | 200 | 400, 404, 409, 415 |
| `PUT` | `/api/v1/productos/{id}/estado` | Activar / inactivar (idempotente) | 200 | 400, 404 |
| `DELETE` | `/api/v1/productos/{id}` | Baja lógica (idempotente) | 204 | 404 |

Todos pueden responder además `500` y `503` (base de datos no disponible, con header `Retry-After`).

**Listado — parámetros de consulta:** `busqueda`, `marca`, `estado` (`Activo` por defecto, `Inactivo`, `Todos`), `unidadMedida`, `precioMinimo`, `precioMaximo`, `ordenarPor` (`Nombre`, `Precio`, `Stock`, `FechaCreacion`), `direccion` (`asc`, `desc`), `pagina` (desde 1), `tamanoPagina` (1–100).

Ejemplos listos para usar en `src/CrudProductos.Api/CrudProductos.http` (Visual Studio los ejecuta con un clic).

---

## 4. Mejoras respecto de ABMPRODUCTOS

### Rutas semánticas y verbos HTTP
* Ruta estándar `/api/v1/productos` (antes `/v1/api/productos`): sustantivo en plural, sin verbos en la URL.
* `PUT` reemplaza, `PATCH` modifica parcialmente, `DELETE` da de baja; el cambio de estado es un subrecurso (`/{id}/estado`) con `PUT` idempotente.
* `POST` responde `201 Created` con header `Location` apuntando al nuevo recurso.
* `DELETE` es **baja lógica** (pasa a `Inactivo`) y conserva el historial; antes borraba físicamente.

### Versionado
* `Asp.Versioning` por segmento de URL; la versión ya no está escrita a mano en la ruta.
* Cada respuesta informa `api-supported-versions`; una versión inexistente (`/api/v9/...`) responde 404 en formato ProblemDetails (la URL no existe).
* Un documento OpenAPI por versión (`/openapi/v1.json`); agregar una v2 es mapear un nuevo grupo con `HasApiVersion(2.0)`.

### Swagger claro y responses definidos
* Swagger UI en `/swagger` con selector de versión, duración de cada request y "Try it out" activo.
* Cada endpoint declara resumen, descripción, tipos de respuesta (`TypedResults` + `Results<...>`) y todos sus códigos de error.
* Los contratos de entrada documentan cada campo con comentarios XML y ejemplos.
* Enums como texto en request y response (`"Kilogramo"`, no `2`); se rechazan valores numéricos.

### Status codes correctos
| Situación | Código |
|---|---|
| Datos inválidos / JSON mal formado / enum inválido | 400 (con el campo exacto) |
| Producto inexistente | 404 |
| Nombre + marca duplicado, modificar un producto inactivo | 409 |
| Content-Type distinto de JSON | 415 |
| Restricción de BD violada | 422 |
| Error inesperado | 500 |
| PostgreSQL caído | 503 + `Retry-After` |

### Separación por capas
* **Domain:** entidad `Producto` con invariantes, catálogo de errores (`ProductoErrores`) y límites en un único lugar (`ProductoReglas`), compartidos por validadores y EF Core.
* **Application:** un archivo por caso de uso (command/query + validador + handler). Patrón **Result**: los errores esperados se devuelven como valor, no como excepciones.
* **Infrastructure:** EF Core, repositorio (escritura), read store (lectura con `AsNoTracking`), migraciones y datos de ejemplo.
* **Api:** solo traduce HTTP ↔ casos de uso. Los contratos HTTP son independientes de los commands, para versionar sin tocar la lógica.

### Errores controlados, sin leaks
* Toda respuesta de error es **ProblemDetails (RFC 9457)** con `traceId`, `correlationId` y, en errores de negocio, un `codigo` estable (`Producto.Duplicado`, `Producto.NoEncontrado`, …).
* Nunca se devuelven stack traces, SQL, nombres de tablas ni mensajes internos del serializador; el detalle completo queda solo en el log.
* Rutas inexistentes (404) y métodos no permitidos (405) también responden ProblemDetails.
* El header `X-Correlation-Id` recibido se valida (formato y largo) para evitar inyección en logs.
* Se elimina el header `Server`; la configuración (`ProductoSettings`) se valida al arrancar.
* La búsqueda escapa `%` y `_` para que el texto del usuario no funcione como comodín.

### Otras mejoras
* Migraciones de EF Core en lugar de `EnsureCreated()`, controladas por configuración (`BaseDeDatos:AplicarMigracionesAlIniciar`).
* Unicidad nombre + marca sin distinguir mayúsculas, verificada en el caso de uso y garantizada por índice único en la BD.
* Paginación determinista (desempate por `Id`) y orden configurable.
* Pruebas unitarias de dominio, validación y caso de uso.

---

## 5. Estructura

```
CRUDPRODUCTOS/
├── CRUDPRODUCTOS.sln
├── Directory.Build.props          # net10.0, nullable, documentación XML
├── Directory.Packages.props       # versiones centralizadas de NuGet
├── docker-compose.yml             # PostgreSQL (y Seq opcional) para desarrollo
├── database/                      # script SQL equivalente a la migración + consultas
├── src/
│   ├── CrudProductos.Domain/          # Producto, enums, errores, Resultado, puertos
│   ├── CrudProductos.Application/     # Commands, Queries, validadores, ISender, behaviors
│   ├── CrudProductos.Infrastructure/  # DbContext, repositorio, read store, migraciones
│   └── CrudProductos.Api/             # Endpoints, contratos, errores, Swagger, Serilog
└── tests/
    └── CrudProductos.UnitTests/
```

---

## 6. Configuración

| Clave | Por defecto | Descripción |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | — | Obligatoria (User Secrets en local) |
| `BaseDeDatos:AplicarMigracionesAlIniciar` | `true` en Development | Crea/actualiza la tabla al iniciar |
| `BaseDeDatos:CargarDatosDeEjemplo` | `true` en Development | Inserta productos de ejemplo si la tabla está vacía |
| `OpenApi:Habilitado` | `true` en Development | Expone `/openapi/v1.json` y `/swagger` |
| `ProductoSettings:PrecioMinimo` / `PrecioMaximo` | 1000 / 50.000.000 | Rango de precio permitido |
| `ProductoSettings:StockMaximo` | 1.000.000 | Stock máximo permitido |
| `Seq:Url` | vacío | Si se define, envía los logs a Seq (`docker compose --profile logs up -d`) |

### Nuevas migraciones
```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add NombreDelCambio --project src/CrudProductos.Infrastructure --startup-project src/CrudProductos.Api --output-dir Persistence/Migrations
```
