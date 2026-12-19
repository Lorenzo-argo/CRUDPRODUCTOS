# syntax=docker/dockerfile:1
# =============================================================================
#  CRUDPRODUCTOS API - imagen multistage
#
#  Etapas:
#    restore -> solo los .csproj y lock files: la cache de paquetes NuGet se
#               reutiliza mientras no cambien las dependencias.
#    build   -> compila la solucion completa.
#    test    -> ejecuta las pruebas unitarias (docker build --target test .)
#    publish -> genera los binarios de la API.
#    final   -> runtime ASP.NET "chiseled": sin shell, sin gestor de paquetes,
#               usuario no root. Solo contiene la app publicada.
#
#  Nada esta hardcodeado: la version llega por --build-arg VERSION y toda la
#  configuracion (connection string, Seq, niveles de log...) por variables de
#  entorno en tiempo de ejecucion (ConfigMap / Secret en Kubernetes).
# =============================================================================

ARG DOTNET_VERSION=10.0

# ---------- restore ----------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION}-noble AS restore
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props CRUDPRODUCTOS.sln ./
COPY src/CrudProductos.Domain/*.csproj         src/CrudProductos.Domain/packages.lock.json         src/CrudProductos.Domain/
COPY src/CrudProductos.Application/*.csproj    src/CrudProductos.Application/packages.lock.json    src/CrudProductos.Application/
COPY src/CrudProductos.Infrastructure/*.csproj src/CrudProductos.Infrastructure/packages.lock.json src/CrudProductos.Infrastructure/
COPY src/CrudProductos.Api/*.csproj            src/CrudProductos.Api/packages.lock.json            src/CrudProductos.Api/
COPY tests/CrudProductos.UnitTests/*.csproj    tests/CrudProductos.UnitTests/packages.lock.json    tests/CrudProductos.UnitTests/

# --locked-mode: falla si las dependencias no coinciden con packages.lock.json (build reproducible).
RUN dotnet restore CRUDPRODUCTOS.sln --locked-mode

# ---------- build ------------------------------------------------------------
FROM restore AS build
ARG BUILD_CONFIGURATION=Release
ARG VERSION=1.1.0
COPY src/ src/
COPY tests/ tests/
RUN dotnet build CRUDPRODUCTOS.sln -c ${BUILD_CONFIGURATION} --no-restore -p:Version=${VERSION}

# ---------- test (opcional: docker build --target test .) --------------------
FROM build AS test
ARG BUILD_CONFIGURATION=Release
RUN dotnet test CRUDPRODUCTOS.sln -c ${BUILD_CONFIGURATION} --no-build

# ---------- publish ----------------------------------------------------------
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG VERSION=1.1.0
RUN dotnet publish src/CrudProductos.Api/CrudProductos.Api.csproj \
        -c ${BUILD_CONFIGURATION} --no-build -o /app/publish \
        -p:UseAppHost=false -p:Version=${VERSION}

# ---------- final ------------------------------------------------------------
# "chiseled-extra" = imagen minima de Ubuntu + ICU (la app usa la cultura "es" en
# los mensajes de validacion, que la variante sin ICU no soporta).
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION}-noble-chiseled-extra AS final
ARG VERSION=1.1.0

LABEL org.opencontainers.image.title="crudproductos-api" \
      org.opencontainers.image.description="API REST CRUD de productos (.NET 10 + PostgreSQL)" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.licenses="MIT"

WORKDIR /app
COPY --from=publish --chown=$APP_UID:$APP_UID /app/publish .

# Valores neutros por defecto; el entorno real los sobrescribe.
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=0

EXPOSE 8080
# Usuario sin privilegios definido por la imagen base (UID 1654).
USER $APP_UID

ENTRYPOINT ["dotnet", "CrudProductos.Api.dll"]
