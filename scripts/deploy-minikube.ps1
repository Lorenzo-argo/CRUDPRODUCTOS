<#
.SYNOPSIS
  Deploy automatizado de CRUDPRODUCTOS en Minikube (Windows / PowerShell).

.DESCRIPTION
  1. Verifica herramientas y arranca Minikube si hace falta.
  2. Construye la imagen de la API dentro de Minikube (sin registro).
  3. Crea el Secret con las contrasenas FUERA del chart (solo la primera vez).
  4. helm upgrade --install y espera a que todo este Ready.
  5. helm test.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File .\scripts\deploy-minikube.ps1

.EXAMPLE
  .\scripts\deploy-minikube.ps1 -Eliminar      # desinstala la release y borra el namespace
#>
[CmdletBinding()]
param(
    [string]$Namespace = "crudproductos",
    [string]$Release = "crudproductos",
    [string]$Version,
    [switch]$Eliminar
)

# "Continue" a proposito: en Windows PowerShell 5.1, con "Stop", cualquier aviso que kubectl/helm
# escriban en stderr se convierte en error. Cada comando se valida por su codigo de salida.
$ErrorActionPreference = "Continue"
$Root = Split-Path -Parent $PSScriptRoot
$Chart = Join-Path $Root "deploy/helm/crudproductos"
$SecretName = "crudproductos-secrets"

function Paso($texto) { Write-Host "`n==> $texto" -ForegroundColor Cyan }
function Ejecutar {
    # Ejecuta un comando externo y corta el script si falla.
    & $args[0] $args[1..($args.Length - 1)]
    if ($LASTEXITCODE -ne 0) { Write-Host "ERROR: fallo '$($args -join ' ')'" -ForegroundColor Red; exit 1 }
}
function Existe {
    # Devuelve $true si el comando externo termina bien (sin mostrar su salida).
    & $args[0] $args[1..($args.Length - 1)] *> $null
    return ($LASTEXITCODE -eq 0)
}

foreach ($cmd in "minikube", "kubectl", "helm") {
    if (-not (Get-Command $cmd -ErrorAction SilentlyContinue)) {
        Write-Host "ERROR: falta '$cmd' en el PATH (ver README, seccion Kubernetes)." -ForegroundColor Red
        exit 1
    }
}

if ($Eliminar) {
    Paso "Eliminando la release $Release y el namespace $Namespace"
    helm uninstall $Release -n $Namespace
    kubectl delete namespace $Namespace
    return
}

if (-not $Version) {
    [xml]$props = Get-Content (Join-Path $Root "Directory.Build.props")
    $Version = ($props.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
}
$Image = "crudproductos-api:$Version"

Paso "Minikube"
if (-not (Existe minikube status)) { Ejecutar minikube start --cpus=2 --memory=4096 }

Paso "Construyendo $Image dentro de Minikube"
Ejecutar minikube image build -t $Image "--build-opt=build-arg=VERSION=$Version" $Root

Paso "Namespace y Secret ($Namespace/$SecretName)"
if (-not (Existe kubectl get namespace $Namespace)) { Ejecutar kubectl create namespace $Namespace }

if (-not (Existe kubectl get secret $SecretName -n $Namespace)) {
    $dbPassword = if ($env:DB_PASSWORD) { $env:DB_PASSWORD } else { [guid]::NewGuid().ToString("N").Substring(0, 24) }
    $seqPassword = if ($env:SEQ_ADMIN_PASSWORD) { $env:SEQ_ADMIN_PASSWORD } else { [guid]::NewGuid().ToString("N").Substring(0, 24) }
    Ejecutar kubectl create secret generic $SecretName -n $Namespace `
        "--from-literal=db-password=$dbPassword" `
        "--from-literal=seq-admin-password=$seqPassword"
    Write-Host "Secret creado con contrasenas aleatorias."
}
else {
    Write-Host "El Secret ya existe: se reutiliza (los datos de PostgreSQL dependen de esa contrasena)."
}

Paso "Helm upgrade --install ($Release, version $Version)"
$buildId = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
Ejecutar helm upgrade --install $Release $Chart `
    --namespace $Namespace `
    -f (Join-Path $Chart "values-minikube.yaml") `
    --set "api.image.tag=$Version" `
    --set-string "api.podAnnotations.crudproductos/build-id=$buildId" `
    --wait --timeout 8m

Paso "helm test"
Ejecutar helm test $Release -n $Namespace --logs

Paso "Listo"
kubectl get pods,svc -n $Namespace
Write-Host @"

API:  minikube service crudproductos-api -n $Namespace --url   (Swagger en /swagger)
Seq:  minikube service crudproductos-seq -n $Namespace --url   (usuario: admin)
Clave de Seq:
  [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String((kubectl get secret $SecretName -n $Namespace -o jsonpath='{.data.seq-admin-password}')))
"@
