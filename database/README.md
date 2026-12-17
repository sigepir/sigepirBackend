# Base de Datos `BD_SIGEPIR` — SIGEPIR (PNSR / MVCS)

**SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos**

Scripts ordenados para **migración limpia desde cero** (convenciones MVCS: `CHAR(1)` `'S'/'N'`, borrado lógico y auditoría).

## Orden de Ejecución (desde cero)

| Orden | Script | Contenido |
|---:|---|---|
| 1 | `00_CreateDatabase.sql` | Crea `[BD_SIGEPIR]` con `READ_COMMITTED_SNAPSHOT`, `FULL` y `QUERY_STORE` |
| 2 | `01_CreateSchemas.sql` | Crea esquemas `[Sec]`, `[Cfg]`, `[Ext]`, `[App]`, `[Aud]` |
| 3 | `02_CreateTables_Sec_Cfg.sql` | Tablas de seguridad y configuración (incluye `EsCoordinador`, `CK_Menus_TipoBadge` v25) |
| 4 | `03_CreateTables_Ext_App_Aud.sql` | Tablas externas, operativas y auditoría (incluye `DestrabeFichas`, `DestrabeCargas`, `CacheSspMonitoreoRaw`, validación semanal y `CortesCerrados`) |
| 5 | `04_ForeignKeys_Indexes.sql` | Claves foráneas, índices y vista `[App].[vw_ProyectoConsolidado]` |
| 6 | `05_Security_u_sigepir.sql` | Asigna permisos mínimos de aplicación al login/usuario `[u_sigepir]` |
| 7 | `06_Seeds_Iniciales.sql` | Catálogos maestros, roles, permisos v25, menús dinámicos (`/seguimiento/vmcs`, `/validar`, `/equipo`, `/destrabe`), usuario admin y parámetros globales |
| 8 *(Dev)* | `07_Seeds_Operativas_Demo.sql` | *(Opcional solo Dev/QA)* Usuarios y registros operativos demo (`EXEC sp_set_session_context N'ALLOW_DEMO', N'S'`) |

## Recreación automática (1 comando)
```powershell
.\Reset_BD_SIGEPIR.ps1
# Con datos demo para Dev/QA:
.\Reset_BD_SIGEPIR.ps1 -IncludeDemoSeeds
```
