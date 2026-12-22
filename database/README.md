# Base de Datos `BD_SIGEPIR` — SIGEPIR (PNSR / MVCS)

**SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos**

Scripts ordenados para **instalación limpia desde cero** en SQL Server (convenciones MVCS: `CHAR(1)` `'S'/'N'`, borrado lógico y auditoría).

---

## 1. Scripts OBLIGATORIOS en QAS y PRODUCCIÓN (ejecutar en orden estricto)

| Orden | Script | Propósito | ¿Ejecutar en PROD? |
|---:|---|---|:---:|
| 1 | `00_CreateDatabase.sql` | Crea `[BD_SIGEPIR]` con `READ_COMMITTED_SNAPSHOT`, `FULL` y `QUERY_STORE` | **SÍ** |
| 2 | `01_CreateSchemas.sql` | Crea los 5 esquemas: `[Sec]`, `[Cfg]`, `[Ext]`, `[App]`, `[Aud]` | **SÍ** |
| 3 | `02_CreateTables_Sec_Cfg.sql` | Tablas de seguridad (`Usuarios`, `Roles`, `Permisos`, `Menus`) y catálogos (`Cfg`) | **SÍ** |
| 4 | `03_CreateTables_Ext_App_Aud.sql` | Tablas externas (`CacheSsp*`, `CacheMef*`, `CacheCurvaS*`), operativas (`ProyectoGestiones`, `Riesgos`, `DestrabeFichas`, `Archivos`, `Notificaciones`, `CortesCerrados`) y auditoría | **SÍ** |
| 5 | `04_ForeignKeys_Indexes.sql` | Claves foráneas, índices de rendimiento y vista `[App].[vw_ProyectoConsolidado]` | **SÍ** |
| 6 | `05_Security_u_sigepir.sql` | Crea el login/usuario `[u_sigepir]` con permisos mínimos de aplicación (cambiar contraseña en PROD antes de ejecutar) | **SÍ** |
| 7 | `06_Seeds_Iniciales.sql` | Catálogos maestros, fuentes (`SSP`, `SSI_MEF`, `INVIERTE_PE`, `SEACE_OECE`, `SIAF_OGEI`, `SIGA_OGEI`), roles, permisos v25, menús dinámicos, parámetros UPP v27.2 (feriados, umbrales) y catálogo completo de alertas `A01`–`A21` | **SÍ** |

> **Documentación técnica generada (`LI-OTI.001` / `LI-OTI.002`):**
> - [DICCIONARIO_DATOS.md](DICCIONARIO_DATOS.md): diccionario completo de las 85 tablas y columnas con clasificación de seguridad (`Pública` / `Confidencial` / `Reservada`).
> - [DIAGRAMA_ER.md](DIAGRAMA_ER.md): diagrama Entidad-Relación actualizado en Mermaid.

> **Importante en Producción:** Después de ejecutar `00` a `06`:
> 1. Cambiar la contraseña del login `[u_sigepir]` y del usuario administrador inicial en `[Sec].[Usuarios]`.
> 2. Ejecutar la sincronización inicial de `SSP` (y `SIAF_OGEI` / `SSI_MEF`) desde `/seguimiento/parametros`.

---

## 2. Script para el servidor SQL de OGEI (NO se ejecuta en `BD_SIGEPIR`)

| Script | Dónde se ejecuta | Propósito |
|---|---|---|
| `Vistas_Referencia_SIAF_SIGA.sql` | Servidor SQL de **OGEI-MVCS** (por DBA OGEI) | Crea las 3 vistas de solo lectura (`vw_SIGEPIR_SIAF_Presupuesto`, `vw_SIGEPIR_SIAF_DevengadoMensual`, `vw_SIGEPIR_SIGA_ContratosProcesos`) que consume `OgeiDataViews` |

---

## 3. Scripts PROHIBIDOS en Producción (SOLO DEV / QA)

| Script | Qué hace | ¿Ejecutar en PROD? |
|---|---|:---:|
| `07_Seeds_Operativas_Demo.sql` | Inserta usuarios ficticios de prueba y registros operativos demo (`ALLOW_DEMO = 'S'`) | **NO — PROHIBIDO** |
| `Reset_BD_SIGEPIR.ps1` | Ejecuta **`DROP DATABASE [BD_SIGEPIR]`** y recrea toda la BD desde cero (pérdida total de datos) | **NO — PROHIBIDO** |

---

## Recreación rápida en DEV local (1 comando)
```powershell
# Solo estructura + catálogos oficiales (00..06):
.\Reset_BD_SIGEPIR.ps1

# Con usuarios y datos demo para pruebas locales (00..07):
.\Reset_BD_SIGEPIR.ps1 -IncludeDemoSeeds
```
