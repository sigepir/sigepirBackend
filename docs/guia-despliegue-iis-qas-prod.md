# Guía Rápida de Despliegue en IIS con Visual Studio — SIGEPIR Backend (DEV / QAS / PROD)

Esta guía implementa la **Opción 1 (Recomendada)**: publicar desde **Visual Studio** y mantener un archivo `appsettings.{Ambiente}.json` (fuera de Git) en la carpeta de cada sitio IIS.

---

## 1. Prerrequisitos del Servidor Windows (IIS)
1. **ASP.NET Core Runtime / Hosting Bundle 10.0** instalado en el servidor IIS.
2. **Application Pool** dedicado por ambiente (`SIGEPIR_API_QAS` / `SIGEPIR_API_PROD`):
   - **Versión de .NET CLR:** `Sin código administrado` (*No Managed Code*)
   - **Modo de canalización:** `Integrado`
   - **Identidad:** `ApplicationPoolIdentity`

---

## 2. Publicar desde Visual Studio (Recomendado)
1. Abre la solución `PNSR.SGPI.slnx` en **Visual Studio 2022 / 2026**.
2. En el **Explorador de soluciones**, haz clic derecho sobre **`PNSR.SGPI.Api`** → **Publicar...** (*Publish...*).
3. Si es la primera vez, crea un perfil:
   - **Destino:** `Carpeta` (*Folder*) → elige una ruta local (ej. `bin\Release\net10.0\publish\`) → **Finalizar**.
4. En **Mostrar todas las opciones** (*Show all settings*), verifica:
   - **Configuración:** `Release`
   - **Plataforma de destino:** `net10.0`
   - **Modo de implementación:** `Dependiente del marco` (*Framework-dependent*)
   - **Runtime de destino:** `Portable`
   - **Opciones de publicación de archivos:** marcar *Eliminar todos los archivos existentes antes de publicar* **solo** en la carpeta local de publish (nunca borres `appsettings.{Ambiente}.json` del servidor IIS).
5. Haz clic en **Publicar** (*Publish*).
   > El archivo [web.config](file:///c:/Users/user/Documents/Programing/PNSR/back-pnsr/PNSR.SGPI.Api/web.config) se incluye automáticamente con `AspNetCoreModuleV2` (`inprocess`) y límite de subida de **100 MB** (`maxAllowedContentLength="104857600"`) para la carga OECE/SEACE y evidencias.

---

## 3. Copiar al Sitio IIS y Configurar el Ambiente

### A. Ambiente **QAS / DEV en IIS** (ej. `C:\inetpub\sigepir-api-qas\`)
1. Detén el Application Pool en IIS (`SIGEPIR_API_QAS`) para evitar archivos bloqueados.
2. Copia todo el contenido de la carpeta `publish\` hacia `C:\inetpub\sigepir-api-qas\` (**sin sobrescribir** tu `appsettings.QAS.json` si ya existe en el servidor).
3. En `web.config` del servidor, asegura el ambiente:
   ```xml
   <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="QAS" />
   ```
   *(En `QAS`, **Swagger** queda habilitado automáticamente en `/swagger`).*
4. Coloca tu archivo **`appsettings.QAS.json`** en la raíz del sitio (`C:\inetpub\sigepir-api-qas\appsettings.QAS.json`). Si es la primera vez, parte de [appsettings.QAS.template.json](file:///c:/Users/user/Documents/Programing/PNSR/back-pnsr/PNSR.SGPI.Api/appsettings.QAS.template.json).
5. Inicia nuevamente el Application Pool.

### B. Ambiente **PROD en IIS** (ej. `C:\inetpub\sigepir-api-prod\`)
1. Detén el Application Pool en IIS (`SIGEPIR_API_PROD`).
2. Copia el contenido de `publish\` hacia `C:\inetpub\sigepir-api-prod\` (**sin sobrescribir** `appsettings.Production.json`).
3. En `web.config` del servidor, mantén:
   ```xml
   <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
   ```
   *(En `Production`, **Swagger** permanece deshabilitado y se fuerza HTTPS/HSTS).*
4. Coloca **`appsettings.Production.json`** (creado desde [appsettings.Production.template.json](file:///c:/Users/user/Documents/Programing/PNSR/back-pnsr/PNSR.SGPI.Api/appsettings.Production.template.json)) con las credenciales productivas entregadas por OTI/OGEI.
5. Inicia el Application Pool.

---

## 4. Seguridad de Archivos en Windows (NTFS)
1. Crear la carpeta `C:\inetpub\sigepir-secrets\` para el JSON de Cuenta de Servicio de Google Drive (`.sa.json`) en QAS/PROD.
2. Dar permisos NTFS de **solo lectura** únicamente a `IIS AppPool\SIGEPIR_API_QAS` (o `SIGEPIR_API_PROD`) sobre `appsettings.{Ambiente}.json` y `C:\inetpub\sigepir-secrets\`.
3. Dar permisos de **escritura** al pool sobre la subcarpeta `.\logs\` dentro del sitio IIS (para logs `stdout`).
4. **CORS:** `Cors:AllowedOrigins` usa únicamente esquema + host (+ puerto), ej. `http://localhost:4200` y `http://192.168.74.12` (sin rutas como `/visor/map`). `Program.cs` normaliza automáticamente cualquier ruta accidental.

---

## 5. Verificación Post-Despliegue
1. `GET http(s)://<servidor>/health/live` → HTTP `200` (`Healthy`).
2. `GET http(s)://<servidor>/health/ready` → HTTP `200` (`sqlserver: Healthy`).
3. En **QAS**: `GET http://<servidor>/swagger` → abre la documentación OpenAPI.
4. En **PROD**: `GET https://<servidor>/swagger` → retorna `404` (deshabilitado).
5. Probar subida de evidencia (Drive), sincronización SIAF/SSP y correo de prueba desde `/seguimiento/parametros`.
