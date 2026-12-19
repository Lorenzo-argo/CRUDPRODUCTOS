# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/); versionado [SemVer](https://semver.org/lang/es/).

## [1.1.0] - 2026-12-18
### Agregado
- Dockerfile multistage con runtime chiseled (no root) y `.dockerignore`.
- `docker-compose.yml` con API + PostgreSQL + Seq, configurado desde `.env`.
- Helm chart `deploy/helm/crudproductos` (API, PostgreSQL, Seq) con plantillas reutilizables, ConfigMap/Secret, probes y `helm test`.
- Scripts de deploy automatizado a Minikube (`scripts/deploy-minikube.ps1` y `.sh`).
- Pipeline de GitHub Actions: restore/build/test, helm lint + kubeconform, imagen Docker (push a GHCR en tags) y deploy a Minikube.
- Restore reproducible con `packages.lock.json`.
- Propiedades de Kubernetes (namespace, pod, nodo) en los logs.
- Pruebas de niveles de log del `LoggingBehavior`.

### Cambiado
- Errores de negocio registrados como `Warning` (antes `Information`) y aviso de casos de uso lentos.
- Logs de inicio (migraciones, datos de ejemplo) con propiedades estructuradas.
- Eventos internos de EF Core que duplicaban errores bajan a `Debug`; los reintentos quedan como `Warning`.
- Sondas `/health` fallidas registradas como `Warning`.
- La carga de datos de ejemplo es segura con varias réplicas (advisory lock).
- Propiedad `Version` de los logs tomada de la versión semántica.

## [1.0.0] - 2026-12-17
### Agregado
- Versión inicial: API CRUD de productos con .NET 10, Clean Architecture, CQRS, EF Core + PostgreSQL, Serilog y Swagger.
