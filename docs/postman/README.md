# Documentación API PNSR SSCPI — Colección Postman

Documentación exportable a **Postman (v2.1.0)** con los **70 endpoints** del backend `PNSR.SGPI.Api` (.NET 10), entornos preconfigurados y scripts automáticos de autenticación JWT, trazabilidad e idempotencia.

---

## 1. Archivos incluidos en esta carpeta

| Archivo | Propósito |
|---|---|
| `PNSR_SSCPI_API.postman_collection.json` | Colección Postman v2.1 con las 9 carpetas y 70 endpoints documentados |
| `PNSR_SSCPI_Local.postman_environment.json` | Entorno local de desarrollo (`https://localhost:44300`) |
| `PNSR_SSCPI_Dev_Server.postman_environment.json` | Entorno servidor de desarrollo IIS (`http://192.168.74.19`) |
| `PNSR_SSCPI_Prod.postman_environment.json` | Entorno producción HTTPS (`https://192.168.74.19`, sin clave precargada) |

---

## 2. Cómo importar y usar en Postman

1. Abre **Postman** → botón **Import** (esquina superior izquierda).
2. Arrastra los 4 archivos `.json` de esta carpeta (`collection` + `environments`).
3. En la esquina superior derecha de Postman, selecciona el **Environment** deseado (`Local`, `Servidor Desarrollo` o `Producción`).
   - *(Si usas HTTPS con certificado autofirmado en `Local` o `Producción`, desactiva **Settings → General → SSL certificate verification = OFF** en Postman).*
4. Ejecuta **`01. Autenticación y Menús → Iniciar Sesión (Login)`**:
   - El script *Post-response* guarda automáticamente `accessToken`, `refreshToken` y `usuarioId` en el entorno activo.
   - Todos los endpoints protegidos heredan `Authorization: Bearer {{accessToken}}` a nivel de colección.
5. Al crear recursos (`Crear Riesgo`, `Crear Compromiso`, `Subir Archivo`), los scripts actualizan automáticamente `riesgoId`, `riesgoVersion`, `compromisoId`, `compromisoVersion` y `archivoId` para encadenar pruebas de lectura/edición.

---

## 3. Comportamiento automático de cabeceras (Pre-request Script)

La colección incluye un script global que inyecta automáticamente:
- **`X-Correlation-Id`**: GUID único por petición para correlación en auditoría (`/api/v1/auditoria/eventos?correlacionId=...`).
- **`Idempotency-Key`**: GUID automático en peticiones `POST`, `PUT` y `PATCH` (soporte `IdempotencyMiddleware`).
- **`If-Match`**: configurado como cabecera opcional en endpoints con control de concurrencia optimista (`Reprogramar Hito`, `Actualizar Riesgo`, `Actualizar Compromiso`).
- **`If-None-Match`**: configurado en `GET /api/v1/pnsr/monitoreo` para validar caché `ETag` / `304 Not Modified`.

---

## 4. Estructura de la colección (70 endpoints)

| Carpeta | Endpoints | Autenticación |
|---|---:|---|
| `00. Salud y Diagnóstico (Health)` | 3 | Pública (`No Auth`) |
| `01. Autenticación y Menús` | 6 | Login/Refresh públicos; resto JWT |
| `02. Catálogos y Parámetros` | 11 | JWT + políticas `parametros.*` / `cortes.*` |
| `03. Dashboard, Cartera y Seguimiento` | 14 | JWT + políticas `dashboard.*`, `proyectos.*`, `seguimiento.*` |
| `04. Riesgos, Compromisos y Priorizados` | 13 | JWT + políticas `riesgos.*`, `compromisos.*`, `priorizados.*` |
| `05. Alertas, Reportes y Archivos` | 7 | JWT + políticas `alertas.*`, `reportes.*`, `archivos.*` |
| `06. Sincronización, Auditoría y Administración` | 12 | JWT + políticas `sincronizacion.*`, `admin.*` |
| `07. Visor Geográfico — PNSR Monitoreo (Público)` | 2 | Pública (`[AllowAnonymous]`) |
| `08. Integración Directa SSP-MVCS` | 2 | JWT + `proyectos.ver` / `sincronizacion.ejecutar` |

---

## 5. Credenciales de desarrollo (Seed `DevBootstrap`)

Clave por defecto en ambiente `Development`: **`Pnsr#2026Ok!`**

| Correo | Rol | Unidad | Validador |
|---|---|---|---|
| `admin.sigepir@vivienda.gob.pe` | `ADMINISTRADOR` | UPP | No |
| `cmendoza@vivienda.gob.pe` | `ANALISTA_UPP` | UPP | No |
| `de@vivienda.gob.pe` | `DIRECCION_EJECUTIVA` | DE | No |
| `lquispe@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | UTP | Sí |
| `atorres@vivienda.gob.pe` | `REGISTRADOR` | UTP | No |
| `jsalas@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | PIASAR | Sí |
| `mhuaman@vivienda.gob.pe` | `REGISTRADOR` | PIASAR | No |
| `rvilchez@vivienda.gob.pe` | `COORDINADOR_VALIDADOR` | AMAZONIA_RURAL | Sí |

---

## 6. Códigos de sección SSP (`sspSeccionTipo` / `tipo`)

| Código | Sección |
|---:|---|
| `1` | Datos Generales y Ubicación |
| `2` | Financiamiento MEF / PIA / PIM |
| `3` | Contratos de Obra y Supervisión |
| `4` | Avances, Plazos y Seguimiento |
| `5` | Liquidación y Recepción |
| `6` | Adelantos |
| `7` | Cartas Fianza |
| `8` | Valorizaciones |
| `9` | Ampliaciones de Plazo |
| `10` | Metas Físicas |
