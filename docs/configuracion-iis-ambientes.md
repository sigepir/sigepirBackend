# Configuración de Ambientes y Secretos en IIS (DEV / QAS / PROD)

Este documento define el estándar oficial de configuración de **SIGEPIR (`PNSR.SGPI.Api`)** para despliegues en **IIS (Windows Server)** sin exponer credenciales en el código fuente.

---

## 1. Estrategia recomendada por ambiente

| Ambiente | Dónde viven los secretos | Cómo se cargan |
|---|---|---|
| **DEV** | `dotnet user-secrets` (`UserSecretsId: pnsr-sgpi-api-dev`) | Automático en `ASPNETCORE_ENVIRONMENT=Development` |
| **QAS (IIS)** | `C:\Secrets\sigepir-qas.secrets.json` (fuera de la carpeta de IIS) | `SIGEPIR_SECRETS_FILE` en `web.config` o variables del AppPool |
| **PROD (IIS)** | `C:\Secrets\sigepir-prod.secrets.json` (fuera de la carpeta de IIS) | `SIGEPIR_SECRETS_FILE` en `web.config` o variables del AppPool |

### ¿Por qué usar `SIGEPIR_SECRETS_FILE` fuera de la carpeta de IIS?
1. **Al republicar el API en IIS no se borran las credenciales**: puedes reemplazar todo el contenido de `C:\inetpub\wwwroot\sigepir-api` sin tocar `C:\Secrets\`.
2. **Permisos NTFS mínimos**: solo `Administrators` y la identidad del Application Pool (`IIS AppPool\SIGEPIR_API`) tienen permiso de lectura sobre `C:\Secrets\`.
3. **Recarga automática (`reloadOnChange: true`)**: si rotas una clave en el archivo de secretos, la configuración se actualiza sin recompilar.
4. **Compatible con variables de entorno nativas de IIS**: si OTI prefiere declarar variables en el sistema operativo o en el *Configuration Editor* de IIS usando doble guion bajo (`__`), estas siempre tienen mayor prioridad que cualquier JSON.

---

## 2. Pasos de instalación única en IIS (QAS y PROD)

1. Instalar **.NET 10 Hosting Bundle** en Windows Server y reiniciar IIS (`iisreset`).
2. Crear el Application Pool **`SIGEPIR_API`** con **Sin código administrado** (*No Managed Code*).
3. Crear la carpeta `C:\Secrets\` y copiar `PNSR.SGPI.Api/secrets.template.json` como:
   - QAS: `C:\Secrets\sigepir-qas.secrets.json`
   - PROD: `C:\Secrets\sigepir-prod.secrets.json`
4. Restringir permisos NTFS en `C:\Secrets\`:
   ```powershell
   icacls "C:\Secrets" /inheritance:r
   icacls "C:\Secrets" /grant "Administrators:(OI)(CI)F"
   icacls "C:\Secrets" /grant "IIS AppPool\SIGEPIR_API:(OI)(CI)R"
   ```
5. En `web.config` (incluido en `PNSR.SGPI.Api/web.config`):
   - QAS: `ASPNETCORE_ENVIRONMENT=Staging` y `SIGEPIR_SECRETS_FILE=C:\Secrets\sigepir-qas.secrets.json`.
   - PROD: `ASPNETCORE_ENVIRONMENT=Production` y `SIGEPIR_SECRETS_FILE=C:\Secrets\sigepir-prod.secrets.json`.
   - Ya incluye `maxAllowedContentLength="104857600"` (100 MB) para cargas masivas OECE/SEACE y Excel VMCS.

---

## 3. Equivalencia a Variables de Entorno de Windows / IIS (opcional)

Si OTI prefiere variables de entorno de Windows en lugar de `SIGEPIR_SECRETS_FILE`, usar exactamente estos nombres:

| Variable de entorno (`__`) | Uso |
|---|---|
| `ConnectionStrings__SqlServerConnection` | Cadena de conexión a `BD_SIGEPIR` (`u_sigepir`) |
| `JwtSettings__SecretKey` | Llave de firma JWT (>= 48 caracteres aleatorios, distinta entre QAS y PROD) |
| `SspApi__Usuario` / `SspApi__Clave` | Credenciales del API oficial SSP-MVCS |
| `OgeiDataViews__Enabled` / `OgeiDataViews__ConnectionString` | `true` y cadena solo lectura hacia vistas SIAF/SIGA de OGEI |
| `FileStorage__Provider` | `GOOGLE_DRIVE` |
| `FileStorage__GoogleDrive__ServiceAccountJsonPath` | Ruta a la clave JSON de Cuenta de Servicio en `C:\Secrets\` |
| `FileStorage__GoogleDrive__RootFolderId` | ID de carpeta en Unidad Compartida de Google Workspace MVCS |
| `FileStorage__GoogleDrive__SharedDriveId` | ID de la Unidad Compartida (si aplica) |
| `FileStorage__GoogleDrive__FolderPrefix` | `SIGEPIR/QAS/Seguimiento` (QAS) o `SIGEPIR/PROD/Seguimiento` (PROD) |
| `EmailSettings__Provider` / `SmtpHost` / `SmtpPort` / `UseSsl` | `SMTP`, servidor institucional MVCS/O365, puerto `587`, `true` |
| `EmailSettings__Username` / `Password` / `FromAddress` | Buzón institucional de notificaciones |
| `EmailSettings__FrontendBaseUrl` | URL del frontend del ambiente (QAS o PROD) |
| `AiSettings__ApiKey` | API Key de Gemini para `Lectura del proyecto (IA)` |
| `Cors__AllowedOrigins__0` | URL exacta del frontend Angular (`https://...`) |
