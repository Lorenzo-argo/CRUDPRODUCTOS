{{/* =========================================================================
     Plantillas reutilizables del chart. Todos los manifiestos las usan para
     nombres, etiquetas, imagenes, Services y volumenes: un solo lugar que
     cambiar y la misma convencion en API, PostgreSQL y Seq.
     ========================================================================= */}}

{{/* Nombre corto del chart. */}}
{{- define "crudproductos.name" -}}
{{- default .Chart.Name .Values.nameOverride | trunc 63 | trimSuffix "-" }}
{{- end }}

{{/* Nombre completo de la release (max. 63 caracteres, limite de DNS). */}}
{{- define "crudproductos.fullname" -}}
{{- if .Values.fullnameOverride }}
{{- .Values.fullnameOverride | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- $name := default .Chart.Name .Values.nameOverride }}
{{- if contains $name .Release.Name }}
{{- .Release.Name | trunc 63 | trimSuffix "-" }}
{{- else }}
{{- printf "%s-%s" .Release.Name $name | trunc 63 | trimSuffix "-" }}
{{- end }}
{{- end }}
{{- end }}

{{/* Nombre de un componente: <fullname>-<componente>. Uso: include "crudproductos.componentName" (dict "ctx" $ "component" "api") */}}
{{- define "crudproductos.componentName" -}}
{{- printf "%s-%s" (include "crudproductos.fullname" .ctx) .component | trunc 63 | trimSuffix "-" }}
{{- end }}

{{- define "crudproductos.chart" -}}
{{- printf "%s-%s" .Chart.Name .Chart.Version | replace "+" "_" | trunc 63 | trimSuffix "-" }}
{{- end }}

{{/* Etiquetas de seleccion (inmutables). Uso: (dict "ctx" $ "component" "api") */}}
{{- define "crudproductos.selectorLabels" -}}
app.kubernetes.io/name: {{ include "crudproductos.name" .ctx }}
app.kubernetes.io/instance: {{ .ctx.Release.Name }}
app.kubernetes.io/component: {{ .component }}
{{- end }}

{{/* Etiquetas estandar de Kubernetes para cualquier recurso. Uso: (dict "ctx" $ "component" "api") */}}
{{- define "crudproductos.labels" -}}
helm.sh/chart: {{ include "crudproductos.chart" .ctx }}
{{ include "crudproductos.selectorLabels" . }}
app.kubernetes.io/version: {{ .ctx.Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .ctx.Release.Service }}
app.kubernetes.io/part-of: crudproductos
{{- end }}

{{/* Referencia de imagen. Uso: include "crudproductos.image" (dict "image" .Values.api.image "default" .Chart.AppVersion) */}}
{{- define "crudproductos.image" -}}
{{- $tag := .image.tag | default .default | toString -}}
{{- printf "%s:%s" .image.repository $tag }}
{{- end }}

{{/* Nombre del Secret con las contrasenas (propio o externo). */}}
{{- define "crudproductos.secretName" -}}
{{- if .Values.secrets.existingSecret }}
{{- .Values.secrets.existingSecret }}
{{- else }}
{{- include "crudproductos.componentName" (dict "ctx" . "component" "secrets") }}
{{- end }}
{{- end }}

{{/* Host de PostgreSQL: el Service interno o una base externa. */}}
{{- define "crudproductos.dbHost" -}}
{{- if .Values.postgres.enabled }}
{{- include "crudproductos.componentName" (dict "ctx" . "component" "postgres") }}
{{- else }}
{{- required "database.host es obligatorio cuando postgres.enabled=false" .Values.database.host }}
{{- end }}
{{- end }}

{{/* URL de ingesta de Seq: el Service interno, una URL externa o vacio. */}}
{{- define "crudproductos.seqUrl" -}}
{{- if .Values.seq.enabled }}
{{- printf "http://%s:%v" (include "crudproductos.componentName" (dict "ctx" . "component" "seq")) .Values.seq.service.ingestionPort }}
{{- else }}
{{- .Values.seq.externalUrl }}
{{- end }}
{{- end }}

{{/* ---------------------------------------------------------------------------
     Service reutilizable. Uso:
       include "crudproductos.service" (dict "ctx" $ "component" "api" "type" "ClusterIP" "headless" false
         "ports" (list (dict "name" "http" "port" 80 "targetPort" "http" "nodePort" "")))
     --------------------------------------------------------------------------- */}}
{{- define "crudproductos.service" -}}
apiVersion: v1
kind: Service
metadata:
  name: {{ include "crudproductos.componentName" . }}
  labels:
    {{- include "crudproductos.labels" . | nindent 4 }}
spec:
  {{- if .headless }}
  clusterIP: None
  {{- else }}
  type: {{ .type | default "ClusterIP" }}
  {{- end }}
  selector:
    {{- include "crudproductos.selectorLabels" . | nindent 4 }}
  ports:
    {{- range .ports }}
    - name: {{ .name }}
      port: {{ .port }}
      targetPort: {{ .targetPort }}
      protocol: TCP
      {{- if and (eq ($.type | default "ClusterIP") "NodePort") .nodePort }}
      nodePort: {{ .nodePort }}
      {{- end }}
    {{- end }}
{{- end }}

{{/* ---------------------------------------------------------------------------
     PersistentVolumeClaim reutilizable. Uso:
       include "crudproductos.pvc" (dict "ctx" $ "component" "seq" "persistence" .Values.seq.persistence)
     --------------------------------------------------------------------------- */}}
{{- define "crudproductos.pvc" -}}
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: {{ include "crudproductos.componentName" . }}-data
  labels:
    {{- include "crudproductos.labels" . | nindent 4 }}
spec:
  accessModes: ["ReadWriteOnce"]
  {{- if .persistence.storageClass }}
  storageClassName: {{ .persistence.storageClass | quote }}
  {{- end }}
  resources:
    requests:
      storage: {{ .persistence.size }}
{{- end }}
