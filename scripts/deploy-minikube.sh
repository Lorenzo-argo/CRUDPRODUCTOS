#!/usr/bin/env bash
# =============================================================================
#  Deploy automatizado de CRUDPRODUCTOS en Minikube (Linux/macOS y CI).
#  En Windows usa scripts/deploy-minikube.ps1 (hace lo mismo).
#
#  1. Verifica herramientas y arranca Minikube si hace falta.
#  2. Construye la imagen de la API dentro de Minikube (sin registro).
#  3. Crea el Secret con las contrasenas FUERA del chart (solo la primera vez).
#  4. helm upgrade --install y espera a que todo este Ready.
#  5. helm test.
#
#  Variables opcionales: NAMESPACE, RELEASE, VERSION, DB_PASSWORD, SEQ_ADMIN_PASSWORD
# =============================================================================
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CHART="$ROOT/deploy/helm/crudproductos"
NAMESPACE="${NAMESPACE:-crudproductos}"
RELEASE="${RELEASE:-crudproductos}"
SECRET_NAME="crudproductos-secrets"
VERSION="${VERSION:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$ROOT/Directory.Build.props")}"
IMAGE="crudproductos-api:$VERSION"

paso() { printf '\n==> %s\n' "$*"; }

for cmd in minikube kubectl helm; do
  command -v "$cmd" >/dev/null 2>&1 || { echo "ERROR: falta '$cmd' en el PATH" >&2; exit 1; }
done

paso "Minikube"
if ! minikube status >/dev/null 2>&1; then
  minikube start --cpus=2 --memory=4096
fi

paso "Construyendo $IMAGE dentro de Minikube"
minikube image build -t "$IMAGE" --build-opt="build-arg=VERSION=$VERSION" "$ROOT"

paso "Namespace y Secret ($NAMESPACE/$SECRET_NAME)"
kubectl get namespace "$NAMESPACE" >/dev/null 2>&1 || kubectl create namespace "$NAMESPACE"
if ! kubectl get secret "$SECRET_NAME" -n "$NAMESPACE" >/dev/null 2>&1; then
  genera() { head -c 32 /dev/urandom | od -An -tx1 | tr -d ' \n' | cut -c1-24; }
  kubectl create secret generic "$SECRET_NAME" -n "$NAMESPACE" \
    --from-literal=db-password="${DB_PASSWORD:-$(genera)}" \
    --from-literal=seq-admin-password="${SEQ_ADMIN_PASSWORD:-$(genera)}"
  echo "Secret creado con contrasenas aleatorias."
else
  echo "El Secret ya existe: se reutiliza (los datos de PostgreSQL dependen de esa contrasena)."
fi

paso "Helm upgrade --install ($RELEASE, version $VERSION)"
helm upgrade --install "$RELEASE" "$CHART" \
  --namespace "$NAMESPACE" \
  -f "$CHART/values-minikube.yaml" \
  --set api.image.tag="$VERSION" \
  --set-string api.podAnnotations.crudproductos/build-id="$(date +%s)" \
  --wait --timeout 8m

paso "helm test"
helm test "$RELEASE" -n "$NAMESPACE" --logs

paso "Listo"
kubectl get pods,svc -n "$NAMESPACE"
cat <<EOF

API:     minikube service crudproductos-api -n $NAMESPACE --url    (Swagger en /swagger)
Seq:     minikube service crudproductos-seq -n $NAMESPACE --url    (usuario: admin)
Clave de Seq:
  kubectl get secret $SECRET_NAME -n $NAMESPACE -o jsonpath='{.data.seq-admin-password}' | base64 -d
EOF
