# Solicitud de Infraestructura, Seguridad e Integraciones (QAS y PROD) — SIGEPIR Backend & BD (PNSR / MVCS)

**Sistema:** SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos  
**Entidad:** Ministerio de Vivienda, Construcción y Saneamiento (MVCS) — Programa Nacional de Saneamiento Rural (PNSR)  
**Alcance del despliegue solicitado:** **Backend API REST (.NET 10 / IIS)** + **Base de Datos SQL Server (`BD_SIGEPIR`)** en ambientes **QAS** y **PROD**.  
*(Nota: El Frontend Angular 22 — Geovisor + módulo SIGEPIR — se desplegará de forma independiente en el servidor del equipo Geovisor, consumiendo este API vía HTTPS + CORS).*

---

## 1. A quién dirigir la solicitud (Flujo institucional MVCS / PNSR)

1. **Destinatario principal (PARA):**
   - **Coordinación de Tecnologías de la Información (TI) — PNSR** *(para gestión ante **OGEI — MVCS**)*:
     - **Oficina de Infraestructura Tecnológica y Comunicaciones (OITC):** servidores IIS QAS/PROD, DNS, firewall, salida HTTPS controlada, certificados SSL y correo SMTP.
     - **Oficina de Base de Datos / DBA:** creación de `BD_SIGEPIR` en QAS y PROD, login `[u_sigepir]`, backups y vistas de solo lectura SIAF/SIGA.
     - **Oficina de Seguridad de la Información (OSI):** hardening TLS/CORS, cuenta de servicio Google Drive y credenciales productivas.
2. **Con copia (CC):**
   - **Dirección Ejecutiva del PNSR** *(patrocinador institucional)*.
   - **Unidad de Planeamiento y Presupuesto (UPP — PNSR)** *(dueño funcional del seguimiento de cartera)*.
   - **Responsable del Geovisor PNSR (Jorge)** *(coordinación de dominios Frontend para CORS y pruebas QAS/PROD)*.
   - **Equipo SSP-MVCS (OGEI)** *(credenciales del API de Monitoreo SSP)*.

---

## 2. Requerimientos de Servidores y Base de Datos (QAS y PROD)

### 2.1 Servidores de Aplicaciones Backend API (.NET 10 sobre IIS)

| Componente | Ambiente QAS (Pruebas / Pre-prod) | Ambiente PROD (Producción) |
|---|---|---|
| **Sistema Operativo** | Windows Server 2019 / 2022 (64 bits) | Windows Server 2022 (64 bits) |
| **Recursos mínimos** | 2 vCPU · 4 GB RAM · 50 GB SSD | 4 vCPU · 8 GB RAM · 80 GB SSD |
| **Servidor Web** | IIS 10+ con compresión dinámica (Brotli / Gzip) | IIS 10+ con compresión dinámica (Brotli / Gzip) |
| **Runtime** | **.NET 10 Hosting Bundle** (ASP.NET Core 10 + ANCM v2) | **.NET 10 Hosting Bundle** (ASP.NET Core 10 + ANCM v2) |
| **Application Pool** | `No Managed Code` · `StartMode = AlwaysRunning` | `No Managed Code` · `StartMode = AlwaysRunning` |
| **Variable de entorno** | `ASPNETCORE_ENVIRONMENT=Staging` (o `QAS`) | `ASPNETCORE_ENVIRONMENT=Production` |

### 2.2 Bases de Datos SQL Server (`BD_SIGEPIR`)

| Componente | Ambiente QAS | Ambiente PROD |
|---|---|---|
| **Motor** | SQL Server 2019 / 2022 Standard (`Modern_Spanish_CI_AS`) | SQL Server 2019 / 2022 Standard (`Modern_Spanish_CI_AS`) |
| **Base de datos** | `BD_SIGEPIR_QAS` (o `BD_SIGEPIR` en instancia QAS) | `BD_SIGEPIR` |
| **Espacio inicial** | 10 GB datos + 5 GB log | 20 GB datos + 10 GB log (crecimiento automático) |
| **Login aplicativo** | `[u_sigepir]` (privilegios mínimos: sin `DELETE` en negocio ni `UPDATE` en `[Aud]`) | `[u_sigepir]` (contraseña distinta a QAS, gestionada por DBA/OTI) |
| **Scripts de instalación** | Scripts consolidados `00`..`06` (5 esquemas MVCS: `Sec`, `Cfg`, `Ext`, `App`, `Aud`) | Scripts consolidados `00`..`06` (sin seeds demo) |
| **Backups** | Diario (retención 7 días) | Completo diario + diferencial cada 6 h (retención mínima 30 días) |

---

## 3. Dominios API, Certificados SSL/TLS y CORS

- **Subdominios API (HTTPS obligatorio TLS 1.2 / 1.3, puerto `443`):**
  - **QAS:** `https://api-sigepir-qas.pnsr.gob.pe` (o subdominio que asigne OGEI).
  - **PROD:** `https://api-sigepir.pnsr.gob.pe`.
- **Certificados SSL:** Certificado wildcard `*.pnsr.gob.pe` o certificados vigentes por ambiente instalados en IIS con redirección `80 → 443`.
- **CORS (`Cors:AllowedOrigins`):** Se configurará únicamente con las URLs del servidor del Geovisor/Frontend que administre Jorge (QAS y PROD) para permitir las peticiones desde el navegador de forma segura.

---

## 4. Conectividad de Red y Firewall (Salida controlada desde servidores API QAS y PROD)

| Destino | Puerto | Protocolo | Uso en SIGEPIR |
|---|---|---|---|
| Servidor SQL Server (`BD_SIGEPIR` QAS / PROD) | `1433` | TCP | Persistencia principal |
| API Monitoreo SSP (`monitoreo.vivienda.gob.pe`) | `443` | HTTPS | Sincronización cartera activa (`tipo=1..10`) y caché del Geovisor |
| **SSI / Invierte.pe MEF (`ofi5.mef.gob.pe`)** | `443` | HTTPS | Consulta directa `invierteWS/Ssi/traeDetInvSSI` (PIA, PIM, Certificado, Comprometido, Devengado, Girado, serie mensual y Curva S) |
| Datos Abiertos MEF (`api.datosabiertos.mef.gob.pe`) | `443` | HTTPS | Respaldo CKAN (opcional) |
| Google APIs (`oauth2.googleapis.com`, `www.googleapis.com`) | `443` | HTTPS | Carga y descarga de evidencias en Google Drive API v3 |
| Google Gemini API (`generativelanguage.googleapis.com`) | `443` | HTTPS | Lectura ejecutiva de proyectos asistida por IA (`gemini-flash-lite-latest`) |
| Servidor SMTP institucional (Office 365 / Relay MVCS) | `587` (o `25`) | SMTP/TLS | Envío de correos de alertas y resúmenes diarios |
| Servidor BD OGEI (SIAF / SIGA — Etapa 2) | `1433` | TCP | Lectura de vistas SQL `ro` de SIAF y SIGA (cuando OGEI habilite) |

---

## 5. Cuentas de Servicio y Credenciales Requeridas (separadas QAS / PROD)

1. **Correo Electrónico Institucional de Notificaciones (SMTP / Relay):**
   - Buzón institucional `notificaciones.sigepir@vivienda.gob.pe` (o autorización Relay por IP de servidores QAS/PROD).
   - Datos: `SmtpHost`, `SmtpPort`, `UseSsl`, `Username`, `Password`.
2. **Almacenamiento de Evidencias en Google Drive:**
   - Cuenta de Servicio Google Cloud (JSON) con **Google Drive API** habilitada.
   - Dos carpetas / unidades compartidas separadas: **`SIGEPIR_Evidencias_QAS`** y **`SIGEPIR_Evidencias_PROD`**, compartidas con el `client_email` de la cuenta de servicio (rol Editor) y entrega de sus respectivos `RootFolderId` (y `SharedDriveId` si aplica).
3. **API Monitoreo SSP (`monitoreo.vivienda.gob.pe`):**
   - Credenciales de cuenta de servicio dedicada (no personal) para sincronización automática en QAS y PROD.
4. **Seguridad aplicativa:**
   - Claves `JwtSettings:SecretKey` distintas para QAS y PROD (≥ 64 caracteres, cargadas en variables de entorno del servidor).
   - Correo institucional del primer usuario Administrador (`ADMIN`) titular y alterno para inicializar `[Sec].[Usuarios]`.

---

## 6. Integración con SIAF y SIGA (Estrategia en 2 etapas)

- **Etapa 1 (Inmediata — ya operativa en SIGEPIR):**
  - **SSP-MVCS** (cartera activa, ubicación, avance físico y cartas fianza) + **SSI MEF (`ofi5.mef.gob.pe/invierteWS/Ssi/traeDetInvSSI`)** (ejecución presupuestal completa, serie mensual de devengado y Curva S).
- **Etapa 2 (Cuando OGEI habilite acceso a réplica SIAF/SIGA — sin requerir desarrollo de APIs):**
  - **3 vistas SQL de solo lectura** (con login `ro`) actualizadas por el ETL nocturno de OGEI:
    1. `vw_SIGEPIR_SIAF_Presupuesto` (anual UE 1443 por `ACT_PROY`/CUI)
    2. `vw_SIGEPIR_SIAF_DevengadoMensual` (mensual `01..12` por CUI)
    3. `vw_SIGEPIR_SIGA_ContratosProcesos` (contratos, órdenes y procesos de selección de saldos de obra por CUI)
