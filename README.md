# CRUDPRODUCTOS

API REST para el CRUD de productos, construida con **.NET 10**, **Minimal APIs**, **Clean Architecture**, **CQRS** (mediador propio `ISender`), **EF Core + PostgreSQL**, **FluentValidation**, **versionado de API**, **OpenAPI + Swagger UI**, **Serilog + Seq**, **Docker multistage** y **Kubernetes con Helm**.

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

> **Opcional con Docker:** copia `.env.example` a `.env`, define `POSTGRES_PASSWORD` y `SEQ_ADMIN_PASSWORD` y ejecuta `docker compose up -d postgres seq`. La base se crea sola (usuario y base según `.env`).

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

> Las secciones 2 a 5 explican cómo correr la API en contenedores, en Kubernetes y en el pipeline.

---

## 2. Contenedor Docker

La imagen se construye con un **Dockerfile multistage** (`restore → build → test → publish → final`):

| Aspecto | Cómo se resuelve |
|---|---|
| Imagen liviana | Runtime `aspnet:10.0-noble-chiseled-extra`: sin shell ni gestor de paquetes, solo la app publicada. Incluye ICU porque la app usa la cultura `es` (con la variante sin ICU la API no arranca). |
| Seguridad | Corre como usuario no root (UID 1654). En Kubernetes, además, con el sistema de archivos de solo lectura. |
| Reproducible | `packages.lock.json` versionados y `dotnet restore --locked-mode`. La cache de NuGet solo se invalida cuando cambian los `.csproj`. |
| Sin hardcode | La versión entra por `--build-arg VERSION` y toda la configuración por variables de entorno. `.dockerignore` deja fuera `appsettings.Development.json`, secretos, `bin/` y `obj/`. |

```powershell
docker build -t crudproductos-api:1.1.0 --build-arg VERSION=1.1.0 .
docker build --target test .          # ejecuta las pruebas dentro del build
```

**Todo junto con Docker Compose** (API + PostgreSQL + Seq):

```powershell
copy .env.example .env        # completa POSTGRES_PASSWORD y SEQ_ADMIN_PASSWORD
docker compose up -d --build
```

* API: http://localhost:8080/swagger
* Seq: http://localhost:5341 (usuario `admin`)

> Si ya tienes PostgreSQL instalado en el puerto 5432, cambia `POSTGRES_PORT` en `.env` (por ejemplo, a 5433).

---

## 3. Kubernetes con Helm (Minikube)

### Requisitos
* [Minikube](https://minikube.sigs.k8s.io/docs/start/), [kubectl](https://kubernetes.io/docs/tasks/tools/) y [Helm 3](https://helm.sh/docs/intro/install/). En Windows: `winget install Kubernetes.minikube Kubernetes.kubectl Helm.Helm`
* Un driver para Minikube (Docker Desktop o Hyper-V)

### Deploy automatizado

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\deploy-minikube.ps1
```

(En Linux, macOS o CI: `./scripts/deploy-minikube.sh`.)

El script:
1. Arranca Minikube si no está corriendo.
2. Construye la imagen **dentro de Minikube**, así que no hace falta un registro.
3. Crea el Secret `crudproductos-secrets` con contraseñas aleatorias, **fuera del chart y fuera de la app**. Solo la primera vez.
4. Ejecuta `helm upgrade --install --wait` y luego `helm test`.

Para acceder:
```powershell
minikube service crudproductos-api -n crudproductos --url    # agrega /swagger
minikube service crudproductos-seq -n crudproductos --url    # Seq, usuario admin
```
Con el driver Docker en Windows, ese comando deja la terminal abierta mientras dure el túnel. Alternativa: `kubectl port-forward svc/crudproductos-api 8080:80 -n crudproductos`.

Para eliminar todo: `.\scripts\deploy-minikube.ps1 -Eliminar`.

### Qué despliega el chart (`deploy/helm/crudproductos`)

| Recurso | Detalle |
|---|---|
| **API** – Deployment | 2 réplicas, RollingUpdate sin caída (`maxUnavailable: 0`), probes `startup`/`liveness` (`/health/live`) y `readiness` (`/health/ready`, comprueba PostgreSQL). Requests y limits de CPU y memoria, no root, filesystem de solo lectura. Un initContainer espera a PostgreSQL. |
| **API** – Service | ClusterIP por defecto; NodePort 30080 en Minikube. |
| **API** – ConfigMap | Toda la configuración no sensible: ambiente, nivel de log, URL de Seq, migraciones, límites de precio y stock, host y usuario de la base. |
| **Secret** | `db-password` y `seq-admin-password`. La connection string se arma en el pod (`$(DB_PASSWORD)`), así que la contraseña nunca está en el ConfigMap ni en el repositorio. |
| **PostgreSQL** – StatefulSet + Service headless | Volumen persistente propio (`volumeClaimTemplates`). |
| **Seq** – Deployment + Service + PVC | Interfaz en el puerto 80 (NodePort 30341 en Minikube) e ingesta en el 5341. |
| **helm test** | Pod que llama a `/health/ready` y a `GET /api/v1/productos`. |

**Plantillas reutilizables** (`templates/_helpers.tpl`): nombres, etiquetas estándar `app.kubernetes.io/*`, referencia de imagen y un **Service** y un **PVC** genéricos que usan la API, PostgreSQL y Seq. Si cambia la configuración, el `checksum/config` del Deployment reinicia los pods automáticamente.

**values.yaml** concentra todo lo que cambia entre ambientes; `values-minikube.yaml` solo sobrescribe lo propio de Minikube. Ejemplos:
```powershell
helm upgrade crudproductos deploy/helm/crudproductos -n crudproductos --reuse-values --set api.replicaCount=3
helm upgrade crudproductos deploy/helm/crudproductos -n crudproductos --reuse-values --set api.config.logLevel=Debug
# Base de datos externa en lugar del PostgreSQL del chart:
#   --set postgres.enabled=false --set database.host=mi-servidor
```

Varias réplicas arrancan a la vez sin conflicto: EF Core toma un lock en la base durante las migraciones, y la carga de datos de ejemplo usa un *advisory lock* de PostgreSQL.

---

## 4. Logs estructurados: Serilog + Seq

**Propiedades en cada evento:** `Servicio`, `Version`, `EnvironmentName`, `MachineName`, `CorrelationId` (header `X-Correlation-Id`), `RequestPath` y `SourceContext`. En Kubernetes se agregan `KubernetesNamespace`, `KubernetesPod` y `KubernetesNode`, que llegan por la Downward API sin tocar código. Los mensajes usan plantillas con propiedades (`Producto {ProductoId} creado: {Nombre} ({Marca})...`), no texto concatenado.

**Niveles:**

| Nivel | Cuándo | Ejemplos |
|---|---|---|
| `Debug` | Detalle técnico; no se emite con el nivel por defecto | Caso de uso completado, sondas `/health` exitosas |
| `Information` | Operación correcta y eventos del ciclo de vida | `HTTP GET ... respondio 200`, `Producto ... creado`, `Migraciones aplicadas` |
| `Warning` | Algo esperado salió mal o puede empeorar | 400, 404, 409, errores de negocio, caso de uso lento (>500 ms), reintento por fallo transitorio de la base, sonda fallida |
| `Error` | Fallo del servidor que requiere atención | 500 no controlado, 503 base de datos caída (una sola vez por petición, con `traceId`) |
| `Fatal` | La API no puede arrancar | Falta la connection string, migración fallida |

Un error genera un solo log: los eventos internos de EF Core que duplicarían el error bajan a `Debug`, porque el `GlobalExceptionHandler` ya lo registra. El nivel se cambia sin recompilar, con `api.config.logLevel` (Helm) o `Serilog__MinimumLevel__Default` (variable de entorno).

**Ver los logs en Seq** (en Minikube: `minikube service crudproductos-seq -n crudproductos --url`):

* Usuario `admin`. La contraseña está en el Secret:
  ```powershell
  [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String((kubectl get secret crudproductos-secrets -n crudproductos -o jsonpath='{.data.seq-admin-password}')))
  ```
  En el primer ingreso, Seq pide cambiarla.
* Consultas útiles:
  * `@Level = 'Warning' or @Level = 'Error'`
  * `Servicio = 'CrudProductos.Api' and StatusCode >= 400`
  * `ProductoId = '...'` (todo lo que pasó con un producto)
  * `CorrelationId = '...'` (una petición de punta a punta)
  * `KubernetesPod like 'crudproductos-api-%'` (comparar réplicas)

En local (Visual Studio), `appsettings.Development.json` envía a `http://localhost:5341`: levanta Seq con `docker compose up -d seq`.

---

## 5. CI/CD y versionado

Pipeline de GitHub Actions en `.github/workflows/ci-cd.yml`, que se ejecuta en cada push y pull request:

| Job | Qué hace |
|---|---|
| `build-test` | `dotnet restore --locked-mode` → `build` → `test`. Publica los resultados de las pruebas (`.trx`). |
| `helm` | `helm lint --strict` y validación de los manifiestos generados con `kubeconform` (Kubernetes 1.31). |
| `docker` | Construye la imagen multistage. Con un tag `vX.Y.Z` la publica en `ghcr.io/<usuario>/crudproductos-api` con los tags `X.Y.Z`, `X.Y` y `sha`. |
| `deploy-minikube` | **Deploy automatizado** en un Minikube efímero del runner, con el mismo script que en local. Después corre `helm test` y una prueba de humo del CRUD. |

**Versionado semántico:** la versión vive en `Directory.Build.props` (`<Version>`), y `Chart.yaml` tiene `appVersion` (tag de la imagen) y `version` (el chart). Para publicar una versión:
1. Sube la versión en los tres lugares y anota los cambios en `CHANGELOG.md`.
2. `git tag v1.2.0 && git push origin v1.2.0`. El pipeline falla si el tag no coincide con `appVersion`.

La versión aparece en la propiedad `Version` de cada log y en la etiqueta `org.opencontainers.image.version` de la imagen.

---

## 6. Tabla `Productos`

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

## 7. Endpoints (v1)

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

## 8. Mejoras respecto de ABMPRODUCTOS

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

## 9. Estructura

```
CRUDPRODUCTOS/
├── CRUDPRODUCTOS.sln
├── Directory.Build.props          # net10.0, version de la app, lock files
├── Directory.Packages.props       # versiones centralizadas de NuGet
├── Dockerfile / .dockerignore     # imagen multistage chiseled, no root
├── docker-compose.yml             # API + PostgreSQL + Seq (config desde .env)
├── CHANGELOG.md
├── .github/workflows/ci-cd.yml    # restore/build/test, helm lint, docker, deploy a Minikube
├── deploy/helm/crudproductos/     # chart: values.yaml, values-minikube.yaml, templates/
├── scripts/                       # deploy-minikube.ps1 / deploy-minikube.sh
├── database/                      # script SQL equivalente a la migracion + consultas
├── src/
│   ├── CrudProductos.Domain/          # Producto, enums, errores, Resultado, puertos
│   ├── CrudProductos.Application/     # Commands, Queries, validadores, ISender, behaviors
│   ├── CrudProductos.Infrastructure/  # DbContext, repositorio, read store, migraciones
│   └── CrudProductos.Api/             # Endpoints, contratos, errores, Swagger, Serilog
└── tests/
    └── CrudProductos.UnitTests/
```

---

## 10. Configuración

| Clave | Por defecto | Descripción |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | — | Obligatoria (User Secrets en local) |
| `BaseDeDatos:AplicarMigracionesAlIniciar` | `true` en Development | Crea/actualiza la tabla al iniciar |
| `BaseDeDatos:CargarDatosDeEjemplo` | `true` en Development | Inserta productos de ejemplo si la tabla está vacía |
| `OpenApi:Habilitado` | `true` en Development | Expone `/openapi/v1.json` y `/swagger` |
| `ProductoSettings:PrecioMinimo` / `PrecioMaximo` | 1000 / 50.000.000 | Rango de precio permitido |
| `ProductoSettings:StockMaximo` | 1.000.000 | Stock máximo permitido |
| `Serilog:MinimumLevel:Default` | `Information` | Nivel mínimo de log (`Debug`, `Information`, `Warning`, `Error`) |
| `Seq:Url` | vacío | Si se define, envía los logs a Seq (`docker compose up -d seq` en local; automático en Kubernetes) |
| `Seq:ApiKey` | vacío | API key de ingesta, si Seq la exige |

### Nuevas migraciones
```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add NombreDelCambio --project src/CrudProductos.Infrastructure --startup-project src/CrudProductos.Api --output-dir Persistence/Migrations
```
